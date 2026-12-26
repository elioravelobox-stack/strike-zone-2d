-- JuegoAR: salas "último en pie" entre amigos.
-- Requiere 01_seguridad_y_amigos.sql. No toca las tablas del juego web.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Tablas ------------------------------------------------------------------
-- La app no las lee ni escribe directamente: todo pasa por las funciones de abajo,
-- así ningún teléfono puede cambiar vidas ni ganadores por su cuenta.

create table if not exists public.salas (
  id uuid primary key default gen_random_uuid(),
  anfitrion_id uuid not null references public.perfiles (id) on delete cascade,
  estado text not null default 'espera' check (estado in ('espera', 'jugando', 'terminada')),
  ronda integer not null default 0,
  ganador_id uuid references public.perfiles (id) on delete set null,
  creada_en timestamptz not null default now()
);

create table if not exists public.sala_jugadores (
  -- Clave por jugador: nadie puede estar en dos salas a la vez.
  jugador_id uuid primary key references public.perfiles (id) on delete cascade,
  sala_id uuid not null references public.salas (id) on delete cascade,
  color text not null check (color in ('rojo', 'azul', 'verde', 'amarillo', 'blanco', 'negro')),
  vida integer not null default 100 check (vida between 0 and 100),
  bajas integer not null default 0,
  revancha boolean not null default false,
  ultimo_impacto timestamptz,
  visto_en timestamptz not null default now(),
  unido_en timestamptz not null default clock_timestamp(),
  unique (sala_id, color)
);

-- Quién eliminó a quién. "asesino" vacío significa que el jugador abandonó.
create table if not exists public.sala_bajas (
  id bigint generated always as identity primary key,
  sala_id uuid not null references public.salas (id) on delete cascade,
  ronda integer not null,
  asesino text,
  victima text not null
);
create index if not exists sala_bajas_sala_idx on public.sala_bajas (sala_id, ronda);

alter table public.salas enable row level security;
alter table public.sala_jugadores enable row level security;
alter table public.sala_bajas enable row level security;
revoke all on table public.salas, public.sala_jugadores, public.sala_bajas from anon, authenticated;
grant all on table public.salas, public.sala_jugadores, public.sala_bajas to service_role;

-- 2. Piezas internas -----------------------------------------------------------

create or replace function privado.estado_sala(sala uuid)
returns jsonb
language sql
stable
security definer
set search_path = ''
as $$
  select jsonb_build_object(
    'id', s.id,
    'estado', s.estado,
    'ronda', s.ronda,
    'anfitrion_id', s.anfitrion_id,
    'ganador_id', s.ganador_id,
    'jugadores', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', j.jugador_id, 'gamertag', p.gamertag, 'color', j.color,
        'vida', j.vida, 'bajas', j.bajas, 'revancha', j.revancha
      ) order by j.unido_en), '[]')
      from public.sala_jugadores j
      join public.perfiles p on p.id = j.jugador_id
      where j.sala_id = s.id
    ),
    'bajas', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', b.id, 'asesino', b.asesino, 'victima', b.victima
      ) order by b.id), '[]')
      from public.sala_bajas b
      where b.sala_id = s.id and b.ronda = s.ronda
    )
  )
  from public.salas s
  where s.id = sala;
$$;

create or replace function privado.comenzar(sala uuid)
returns void
language sql
security definer
set search_path = ''
as $$
  delete from public.sala_bajas where sala_id = sala;
  update public.salas
  set estado = 'jugando', ronda = ronda + 1, ganador_id = null
  where id = sala;
  update public.sala_jugadores
  set vida = 100, bajas = 0, revancha = false, ultimo_impacto = null, visto_en = now()
  where sala_id = sala;
$$;

-- Aplica las consecuencias de un cambio: sala vacía, nuevo anfitrión, fin de partida o revancha.
-- Quien la llama ya tiene bloqueada la fila de la sala.
create or replace function privado.revisar_sala(sala uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  s public.salas;
  total integer;
  vivos integer;
  listos integer;
begin
  select * into s from public.salas where id = sala;
  select count(*), count(*) filter (where vida > 0), count(*) filter (where revancha)
  into total, vivos, listos
  from public.sala_jugadores where sala_id = sala;

  if total = 0 then
    delete from public.salas where id = sala;
    return;
  end if;

  if not exists (
    select 1 from public.sala_jugadores where sala_id = sala and jugador_id = s.anfitrion_id
  ) then
    update public.salas set anfitrion_id = (
      select jugador_id from public.sala_jugadores where sala_id = sala order by unido_en limit 1
    ) where id = sala;
  end if;

  if s.estado = 'jugando' and vivos <= 1 then
    update public.salas set estado = 'terminada', ganador_id = (
      select jugador_id from public.sala_jugadores where sala_id = sala and vida > 0
    ) where id = sala;
  elsif s.estado = 'terminada' and total = 1 then
    -- Los demás se fueron: vuelve a esperar jugadores.
    update public.salas set estado = 'espera', ganador_id = null where id = sala;
    update public.sala_jugadores set vida = 100, bajas = 0, revancha = false where sala_id = sala;
  elsif s.estado = 'terminada' and listos = total then
    perform privado.comenzar(sala);
  end if;
end;
$$;

-- Saca a un jugador de su sala. Si estaba vivo en plena partida, se anuncia el abandono.
create or replace function privado.sacar_de_sala(jugador uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  sala uuid;
  s public.salas;
  quitado public.sala_jugadores;
begin
  select sala_id into sala from public.sala_jugadores where jugador_id = jugador;
  if sala is null then
    return;
  end if;

  select * into s from public.salas where id = sala for update;
  delete from public.sala_jugadores where jugador_id = jugador and sala_id = sala returning * into quitado;
  if quitado.jugador_id is null then
    return;
  end if;

  if s.estado = 'jugando' and quitado.vida > 0 then
    insert into public.sala_bajas (sala_id, ronda, victima)
    select sala, s.ronda, gamertag from public.perfiles where id = jugador;
  end if;
  perform privado.revisar_sala(sala);
end;
$$;

-- 3. Funciones que llama la app --------------------------------------------------
-- Todas devuelven el estado completo de la sala, o null si el jugador no está en ninguna.

create or replace function public.crear_sala(color_ropa text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  sala uuid;
begin
  perform privado.sacar_de_sala(yo);

  -- Salas olvidadas: nadie ha dado señales en 10 minutos.
  delete from public.salas s where not exists (
    select 1 from public.sala_jugadores j
    where j.sala_id = s.id and j.visto_en > now() - interval '10 minutes'
  );

  insert into public.salas (anfitrion_id) values (yo) returning id into sala;
  insert into public.sala_jugadores (jugador_id, sala_id, color) values (yo, sala, color_ropa);
  return privado.estado_sala(sala);
end;
$$;

create or replace function public.unirse_sala(sala uuid, color_ropa text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  s public.salas;
begin
  if exists (select 1 from public.sala_jugadores where jugador_id = yo and sala_id = sala) then
    return privado.estado_sala(sala);
  end if;
  perform privado.sacar_de_sala(yo);

  select * into s from public.salas where id = sala for update;
  if s.id is null then
    raise exception 'Esa sala ya no existe.';
  end if;
  if not exists (
    select 1
    from public.sala_jugadores j
    join public.amigos a
      on (a.usuario_id = yo and a.amigo_id = j.jugador_id)
      or (a.amigo_id = yo and a.usuario_id = j.jugador_id)
    where j.sala_id = sala and a.estado = 'aceptado'
  ) then
    raise exception 'Solo puedes entrar en salas de tus amigos.';
  end if;
  if s.estado = 'jugando' then
    raise exception 'La partida ya empezó. Espera a que termine.';
  end if;
  if (select count(*) from public.sala_jugadores j where j.sala_id = sala) >= 6 then
    raise exception 'La sala está llena.';
  end if;
  if exists (select 1 from public.sala_jugadores j where j.sala_id = sala and j.color = color_ropa) then
    raise exception 'Ese color ya está ocupado. Elige otro.';
  end if;

  -- Quien llega entre partidas cuenta como listo para la siguiente.
  insert into public.sala_jugadores (jugador_id, sala_id, color, revancha)
  values (yo, sala, color_ropa, s.estado = 'terminada');
  return privado.estado_sala(sala);
end;
$$;

create or replace function public.salir_sala()
returns void
language sql
security definer
set search_path = ''
as $$
  select privado.sacar_de_sala(auth.uid());
$$;

create or replace function public.empezar_partida()
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  s public.salas;
begin
  select * into s from public.salas
  where anfitrion_id = auth.uid() and estado = 'espera'
    and id = (select sala_id from public.sala_jugadores where jugador_id = auth.uid())
  for update;
  if s.id is null then
    raise exception 'Solo quien creó la sala puede empezar.';
  end if;
  if (select count(*) from public.sala_jugadores where sala_id = s.id) < 2 then
    raise exception 'Hacen falta al menos 2 jugadores.';
  end if;

  perform privado.comenzar(s.id);
  return privado.estado_sala(s.id);
end;
$$;

-- Resta vida a la víctima: 10 puntos por impacto. El teléfono agrupa varios impactos en un envío;
-- el servidor no acepta más de los que el arma puede disparar en ese tiempo.
create or replace function public.impactar(victima uuid, impactos integer)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  sala uuid;
  s public.salas;
  tirador public.sala_jugadores;
  validos integer;
  vida_final integer;
begin
  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  if sala is null then
    return null;
  end if;

  -- El bloqueo ordena los disparos simultáneos: un eliminado ya no puede eliminar a nadie.
  select * into s from public.salas where id = sala for update;
  select * into tirador from public.sala_jugadores where jugador_id = yo and sala_id = sala;

  if s.estado = 'jugando' and tirador.vida > 0 and victima <> yo then
    validos := least(impactos, 4, case
      when tirador.ultimo_impacto is null then 4
      else floor(extract(epoch from clock_timestamp() - tirador.ultimo_impacto) / 0.1)::integer
    end);

    if validos > 0 then
      update public.sala_jugadores
      set vida = greatest(vida - 10 * validos, 0)
      where jugador_id = victima and sala_id = sala and vida > 0
      returning vida into vida_final;

      if vida_final is not null then
        update public.sala_jugadores
        set ultimo_impacto = clock_timestamp(), bajas = bajas + (vida_final = 0)::integer
        where jugador_id = yo;
      end if;

      if vida_final = 0 then
        insert into public.sala_bajas (sala_id, ronda, asesino, victima)
        select sala, s.ronda, a.gamertag, v.gamertag
        from public.perfiles a, public.perfiles v
        where a.id = yo and v.id = victima;
        perform privado.revisar_sala(sala);
      end if;
    end if;
  end if;

  return privado.estado_sala(sala);
end;
$$;

-- "Volver a jugar": cuando todos los presentes aceptan, empieza otra ronda sola.
create or replace function public.pedir_revancha()
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  sala uuid;
begin
  select sala_id into sala from public.sala_jugadores where jugador_id = auth.uid();
  perform 1 from public.salas where id = sala for update;
  update public.sala_jugadores set revancha = true
  where jugador_id = auth.uid()
    and exists (select 1 from public.salas where id = sala and estado = 'terminada');
  if found then
    perform privado.revisar_sala(sala);
  end if;
  return privado.estado_sala(sala);
end;
$$;

-- La app la llama cada segundo: avisa que sigue ahí y recibe el estado al día.
-- Quien lleva 25 segundos sin avisar (app cerrada, sin Internet) sale de la sala.
create or replace function public.latido_sala()
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  sala uuid;
  ausente uuid;
begin
  update public.sala_jugadores set visto_en = now()
  where jugador_id = yo and visto_en < now() - interval '5 seconds';

  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  for ausente in
    select jugador_id from public.sala_jugadores
    where sala_id = sala and visto_en < now() - interval '25 seconds'
  loop
    perform privado.sacar_de_sala(ausente);
  end loop;
  return privado.estado_sala(sala);
end;
$$;

-- Salas de amigos en las que se puede entrar ahora mismo.
create or replace function public.salas_de_amigos()
returns table (amigo_id uuid, sala_id uuid)
language sql
stable
security definer
set search_path = ''
as $$
  select j.jugador_id, j.sala_id
  from public.amigos a
  join public.sala_jugadores j
    on j.jugador_id = case when a.usuario_id = auth.uid() then a.amigo_id else a.usuario_id end
  join public.salas s on s.id = j.sala_id
  where auth.uid() in (a.usuario_id, a.amigo_id)
    and a.estado = 'aceptado'
    and s.estado <> 'jugando'
    and j.visto_en > now() - interval '25 seconds';
$$;

-- 4. Permisos ----------------------------------------------------------------------

revoke execute on function
  privado.estado_sala(uuid), privado.comenzar(uuid), privado.revisar_sala(uuid), privado.sacar_de_sala(uuid)
  from public, anon, authenticated;

revoke execute on function
  public.crear_sala(text), public.unirse_sala(uuid, text), public.salir_sala(), public.empezar_partida(),
  public.impactar(uuid, integer), public.pedir_revancha(), public.latido_sala(), public.salas_de_amigos()
  from public, anon, authenticated;

grant execute on function
  public.crear_sala(text), public.unirse_sala(uuid, text), public.salir_sala(), public.empezar_partida(),
  public.impactar(uuid, integer), public.pedir_revancha(), public.latido_sala(), public.salas_de_amigos()
  to authenticated;

notify pgrst, 'reload schema';

commit;
