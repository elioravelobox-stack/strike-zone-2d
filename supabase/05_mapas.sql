-- Partidas en un mapa 3D: cada jugador tiene 3 vidas y reaparece en su sitio de inicio.
-- Se ejecuta una sola vez, después de 04_personajes.sql. Si se repite, no cambia nada.
-- El movimiento no pasa por aquí: el servidor solo decide vidas, bajas y ganador.

begin;

-- 1. Datos -------------------------------------------------------------------------

alter table public.salas add column if not exists mapa text
  check (mapa in ('templo', 'puerto', 'desierto')); -- vacío: partida con cámara

alter table public.sala_jugadores
  add column if not exists vidas integer not null default 1 check (vidas between 0 and 3),
  add column if not exists puesto integer not null default 0,
  add column if not exists protegido_hasta timestamptz;

create table if not exists public.sala_invitados (
  sala_id uuid not null references public.salas (id) on delete cascade,
  jugador_id uuid not null references public.perfiles (id) on delete cascade,
  primary key (sala_id, jugador_id)
);
alter table public.sala_invitados enable row level security;
revoke all on table public.sala_invitados from anon, authenticated;
grant all on table public.sala_invitados to service_role;

-- 2. Piezas internas ---------------------------------------------------------------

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
    'mapa', s.mapa,
    'anfitrion_id', s.anfitrion_id,
    'ganador_id', s.ganador_id,
    'jugadores', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', j.jugador_id, 'gamertag', p.gamertag, 'color', j.color,
        'arma', case when s.estado = 'jugando' then j.arma else coalesce(g.arma, j.arma) end,
        'personaje', coalesce(g.personaje, 'jaguar'),
        'vida', j.vida, 'vidas', j.vidas, 'puesto', j.puesto,
        'bajas', j.bajas, 'revancha', j.revancha
      ) order by j.unido_en), '[]')
      from public.sala_jugadores j
      join public.perfiles p on p.id = j.jugador_id
      left join public.progreso_ar g on g.jugador_id = j.jugador_id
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

-- Prepara a los jugadores al empezar cada ronda. Aparte de "comenzar" para no repetirla entera.
create or replace function privado.repartir_vidas()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  update public.sala_jugadores j
  set vidas = case when new.mapa is null then 1 else 3 end,
    puesto = r.puesto,
    protegido_hasta = null
  from (
    select jugador_id, row_number() over (order by random()) - 1 as puesto
    from public.sala_jugadores where sala_id = new.id
  ) r
  where j.jugador_id = r.jugador_id;
  return null;
end;
$$;

drop trigger if exists repartir_vidas on public.salas;
create trigger repartir_vidas after update of ronda on public.salas
  for each row when (new.ronda > old.ronda) execute function privado.repartir_vidas();

-- 3. Funciones que llama la app ----------------------------------------------------

create or replace function public.crear_sala_mapa(mapa_elegido text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  sala uuid;
begin
  sala := (public.crear_sala('rojo') ->> 'id')::uuid;
  update public.salas set mapa = mapa_elegido where id = sala;
  return privado.estado_sala(sala);
end;
$$;

-- El anfitrión puede cambiar de mapa mientras espera.
create or replace function public.elegir_mapa(mapa_elegido text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  sala uuid;
begin
  update public.salas set mapa = mapa_elegido
  where anfitrion_id = auth.uid() and estado <> 'jugando' and mapa is not null and mapa_elegido is not null
  returning id into sala;
  if sala is null then
    raise exception 'Solo quien creó la sala puede elegir el mapa.';
  end if;
  return privado.estado_sala(sala);
end;
$$;

-- En los mapas el color no se elige: a cada uno le toca uno libre.
create or replace function public.unirse_sala_mapa(sala uuid)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  libre text;
begin
  -- Con la sala bloqueada, dos que entran a la vez no reciben el mismo color.
  perform 1 from public.salas where id = sala and mapa is not null for update;
  if not found then
    raise exception 'Esa sala ya no existe.';
  end if;
  select c into libre from unnest(array['rojo', 'azul', 'verde', 'amarillo', 'blanco', 'negro']) with ordinality t(c, n)
  where not exists (select 1 from public.sala_jugadores j where j.sala_id = sala and j.color = c)
  order by n limit 1;
  return public.unirse_sala(sala, coalesce(libre, 'rojo'));
end;
$$;

create or replace function public.invitar_a_sala(amigo uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
begin
  if not exists (
    select 1 from public.amigos a where a.estado = 'aceptado'
      and ((a.usuario_id = yo and a.amigo_id = amigo) or (a.amigo_id = yo and a.usuario_id = amigo))
  ) then
    raise exception 'Solo puedes invitar a tus amigos.';
  end if;
  insert into public.sala_invitados (sala_id, jugador_id)
  select sala_id, amigo from public.sala_jugadores where jugador_id = yo
  on conflict do nothing;
end;
$$;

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
  vidas_antes integer;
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
        and (protegido_hasta is null or protegido_hasta <= ahora)
      returning vida, vidas into vida_final, vidas_antes;

      if vida_final is not null then
        update public.sala_jugadores
        set ultimo_impacto = desde + validos * regla.segundos * interval '1 second',
          bajas = bajas + (vida_final = 0)::integer
        where jugador_id = yo;
      end if;

      if vida_final = 0 then
        -- Con vidas de reserva reaparece al momento en su sitio, y dos segundos nadie puede herirlo.
        update public.sala_jugadores
        set vidas = vidas - 1,
          vida = case when vidas > 1 then 100 else 0 end,
          protegido_hasta = case when vidas > 1 then ahora + interval '2 seconds' end
        where jugador_id = victima;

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

-- Salas de amigos en las que se puede entrar ahora mismo, con cámara o en un mapa.
create or replace function public.salas_abiertas()
returns table (amigo_id uuid, sala_id uuid, colores text[], mapa text, invitado boolean)
language sql
stable
security definer
set search_path = ''
as $$
  select j.jugador_id, j.sala_id,
    array(select otro.color from public.sala_jugadores otro where otro.sala_id = j.sala_id),
    s.mapa,
    exists (select 1 from public.sala_invitados i where i.sala_id = s.id and i.jugador_id = auth.uid())
  from public.amigos a
  join public.sala_jugadores j
    on j.jugador_id = case when a.usuario_id = auth.uid() then a.amigo_id else a.usuario_id end
  join public.salas s on s.id = j.sala_id
  where auth.uid() in (a.usuario_id, a.amigo_id)
    and a.estado = 'aceptado'
    and s.estado <> 'jugando'
    and j.visto_en > now() - interval '25 seconds';
$$;

-- Las versiones anteriores de la app abrirían la cámara en un mapa: a ellas no se les ofrecen esas salas.
create or replace function public.salas_de_amigos()
returns table (amigo_id uuid, sala_id uuid, colores text[])
language sql
stable
security definer
set search_path = ''
as $$
  select amigo_id, sala_id, colores from public.salas_abiertas() where mapa is null;
$$;

-- 4. Permisos ----------------------------------------------------------------------

revoke execute on function privado.repartir_vidas() from public, anon, authenticated;
revoke execute on function
  public.crear_sala_mapa(text), public.elegir_mapa(text), public.unirse_sala_mapa(uuid),
  public.invitar_a_sala(uuid), public.salas_abiertas()
  from public, anon, authenticated;
grant execute on function
  public.crear_sala_mapa(text), public.elegir_mapa(text), public.unirse_sala_mapa(uuid),
  public.invitar_a_sala(uuid), public.salas_abiertas()
  to authenticated;

notify pgrst, 'reload schema';

commit;
