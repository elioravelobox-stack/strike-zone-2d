-- JuegoAR: armas que se ganan con logros, y colores ya ocupados en cada sala.
-- Requiere 01_seguridad_y_amigos.sql y 02_salas.sql. No toca las tablas del juego web.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Tablas ------------------------------------------------------------------

-- Lo que lleva hecho cada jugador. Solo se cambia con las funciones de abajo.
create table if not exists public.progreso_ar (
  jugador_id uuid primary key references public.perfiles (id) on delete cascade,
  arma text not null default 'rifle',
  drones integer not null default 0,
  partidas integer not null default 0,
  bajas integer not null default 0,
  victorias integer not null default 0
);
alter table public.progreso_ar enable row level security;
revoke all on table public.progreso_ar from anon, authenticated;
grant all on table public.progreso_ar to service_role;

-- Reglas de cada arma. Para cambiar un logro basta con editar su "meta" aquí.
create table if not exists privado.armas (
  clave text primary key,
  orden integer not null,
  dano integer not null,
  -- Tiempo mínimo entre impactos, y cuántos se aceptan de golpe si la red los junta.
  segundos double precision not null,
  tope integer not null,
  logro text check (logro in ('drones', 'partidas', 'bajas', 'victorias')),
  meta integer not null default 0
);

insert into privado.armas (clave, orden, dano, segundos, tope, logro, meta) values
  ('rifle',    1, 10, 0.1,   4, null,        0),
  ('uzi',      2,  8, 0.065, 7, 'drones',    15),
  ('escopeta', 3, 50, 0.8,   2, 'partidas',  3),
  ('ak47',     4, 15, 0.12,  4, 'bajas',     5),
  ('m4',       5, 12, 0.09,  5, 'victorias', 3)
on conflict (clave) do update set
  orden = excluded.orden, dano = excluded.dano, segundos = excluded.segundos,
  tope = excluded.tope, logro = excluded.logro, meta = excluded.meta;

-- Arma con la que cada uno juega la ronda. Se fija al empezar.
alter table public.sala_jugadores add column if not exists arma text not null default 'rifle';

-- 2. Progreso y armas ----------------------------------------------------------

create or replace function privado.llevas(p public.progreso_ar, logro text)
returns integer
language sql
immutable
set search_path = ''
as $$
  select case logro
    when 'drones' then p.drones
    when 'partidas' then p.partidas
    when 'bajas' then p.bajas
    when 'victorias' then p.victorias
    else 0
  end;
$$;

create or replace function privado.progreso(jugador uuid)
returns jsonb
language sql
stable
security definer
set search_path = ''
as $$
  select jsonb_build_object(
    'arma', p.arma,
    'armas', (
      select jsonb_agg(jsonb_build_object(
        'clave', a.clave, 'logro', coalesce(a.logro, ''), 'meta', a.meta,
        'llevas', least(privado.llevas(p, a.logro), a.meta),
        'ganada', privado.llevas(p, a.logro) >= a.meta
      ) order by a.orden)
      from privado.armas a
    )
  )
  from public.progreso_ar p
  where p.jugador_id = jugador;
$$;

create or replace function public.mi_progreso()
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.progreso_ar (jugador_id) values (auth.uid()) on conflict do nothing;
  return privado.progreso(auth.uid());
end;
$$;

-- La práctica ocurre en el teléfono, así que los drones los cuenta la app. Por eso solo dan la primera arma.
create or replace function public.sumar_drones(cantidad integer)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.progreso_ar as p (jugador_id, drones)
  values (auth.uid(), least(greatest(cantidad, 0), 20))
  on conflict (jugador_id) do update set drones = p.drones + excluded.drones;
  return privado.progreso(auth.uid());
end;
$$;

create or replace function public.equipar_arma(clave_arma text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.progreso_ar (jugador_id) values (auth.uid()) on conflict do nothing;
  update public.progreso_ar p set arma = clave_arma
  from privado.armas a
  where p.jugador_id = auth.uid() and a.clave = clave_arma and privado.llevas(p, a.logro) >= a.meta;
  if not found then
    raise exception 'Todavía no has ganado esa arma.';
  end if;
  return privado.progreso(auth.uid());
end;
$$;

-- 3. Cambios en las salas --------------------------------------------------------
-- Sustituyen a las funciones del mismo nombre de 02_salas.sql.

-- Ahora incluye el arma de cada jugador.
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
        'id', j.jugador_id, 'gamertag', p.gamertag, 'color', j.color, 'arma', j.arma,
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

-- Cada uno empieza la ronda con el arma que tenga equipada.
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
  update public.sala_jugadores j
  set vida = 100, bajas = 0, revancha = false, ultimo_impacto = null, visto_en = now(),
    arma = coalesce((select p.arma from public.progreso_ar p where p.jugador_id = j.jugador_id), 'rifle')
  where j.sala_id = sala;
$$;

-- Al terminar una partida, suma la partida a todos y la victoria a quien quedó en pie.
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

    insert into public.progreso_ar as p (jugador_id, partidas, victorias)
    select jugador_id, 1, (vida > 0)::integer from public.sala_jugadores where sala_id = sala
    on conflict (jugador_id) do update
    set partidas = p.partidas + 1, victorias = p.victorias + excluded.victorias;
  elsif s.estado = 'terminada' and total = 1 then
    -- Los demás se fueron: vuelve a esperar jugadores.
    update public.salas set estado = 'espera', ganador_id = null where id = sala;
    update public.sala_jugadores set vida = 100, bajas = 0, revancha = false where sala_id = sala;
  elsif s.estado = 'terminada' and listos = total then
    perform privado.comenzar(sala);
  end if;
end;
$$;

-- El daño y la rapidez dependen del arma con la que se empezó la ronda.
create or replace function public.impactar(victima uuid, impactos integer)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  ahora timestamptz;
  desde timestamptz;
  sala uuid;
  s public.salas;
  tirador public.sala_jugadores;
  regla privado.armas;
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
  select * into regla from privado.armas where clave = tirador.arma;

  if s.estado = 'jugando' and tirador.vida > 0 and victima <> yo then
    -- Los impactos que no se gastan se guardan hasta el tope, por si la red retrasa un envío.
    ahora := clock_timestamp();
    desde := greatest(
      coalesce(tirador.ultimo_impacto, '-infinity'),
      ahora - regla.tope * regla.segundos * interval '1 second'
    );
    validos := least(impactos, regla.tope,
      floor(extract(epoch from ahora - desde) / regla.segundos + 0.001)::integer);

    if validos > 0 then
      update public.sala_jugadores
      set vida = greatest(vida - regla.dano * validos, 0)
      where jugador_id = victima and sala_id = sala and vida > 0
      returning vida into vida_final;

      if vida_final is not null then
        update public.sala_jugadores
        set ultimo_impacto = desde + validos * regla.segundos * interval '1 second',
          bajas = bajas + (vida_final = 0)::integer
        where jugador_id = yo;
      end if;

      if vida_final = 0 then
        insert into public.sala_bajas (sala_id, ronda, asesino, victima)
        select sala, s.ronda, a.gamertag, v.gamertag
        from public.perfiles a, public.perfiles v
        where a.id = yo and v.id = victima;

        insert into public.progreso_ar as p (jugador_id, bajas) values (yo, 1)
        on conflict (jugador_id) do update set bajas = p.bajas + 1;
        perform privado.revisar_sala(sala);
      end if;
    end if;
  end if;

  return privado.estado_sala(sala);
end;
$$;

-- Ahora dice también qué colores están ocupados, para no ofrecerlos a quien va a entrar.
drop function if exists public.salas_de_amigos();
create function public.salas_de_amigos()
returns table (amigo_id uuid, sala_id uuid, colores text[])
language sql
stable
security definer
set search_path = ''
as $$
  select j.jugador_id, j.sala_id,
    array(select otro.color from public.sala_jugadores otro where otro.sala_id = j.sala_id)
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

revoke all on table privado.armas from public, anon, authenticated;

revoke execute on function
  privado.llevas(public.progreso_ar, text), privado.progreso(uuid),
  public.mi_progreso(), public.sumar_drones(integer), public.equipar_arma(text), public.salas_de_amigos()
  from public, anon, authenticated;

grant execute on function
  public.mi_progreso(), public.sumar_drones(integer), public.equipar_arma(text), public.salas_de_amigos()
  to authenticated;

notify pgrst, 'reload schema';

commit;
