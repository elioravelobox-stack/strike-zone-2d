-- JuegoAR: tres personajes más y camuflajes míticos para las armas, que se ganan con logros.
-- Requiere 01 a 05. No toca las tablas del juego web, y las versiones anteriores de la app siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Datos -------------------------------------------------------------------------

insert into privado.personajes (clave, orden, logro, meta) values
  ('gorgona',  9, 'drones',    75),
  ('golem',   10, 'partidas',  30),
  ('fenix',   11, 'victorias', 20)
on conflict (clave) do update set
  orden = excluded.orden, logro = excluded.logro, meta = excluded.meta;

-- Un camuflaje ganado sirve para todas las armas. Para cambiar un logro basta con editar su "meta" aquí.
create table if not exists privado.camuflajes (
  clave text primary key,
  orden integer not null,
  logro text not null check (logro in ('drones', 'partidas', 'bajas', 'victorias')),
  meta integer not null
);

insert into privado.camuflajes (clave, orden, logro, meta) values
  ('jade',      1, 'drones',    30),
  ('obsidiana', 2, 'partidas',  5),
  ('hielo',     3, 'victorias', 2),
  ('magma',     4, 'bajas',     15),
  ('dragon',    5, 'bajas',     40),
  ('galaxia',   6, 'victorias', 15)
on conflict (clave) do update set
  orden = excluded.orden, logro = excluded.logro, meta = excluded.meta;

-- El que lleva cada arma, por ejemplo {"uzi": "jade"}. Las que no están van con su aspecto original.
alter table public.progreso_ar add column if not exists camuflajes jsonb not null default '{}';

-- 2. Progreso y elección -----------------------------------------------------------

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
        'ganada', privado.llevas(p, a.logro) >= a.meta,
        'camuflaje', coalesce(p.camuflajes ->> a.clave, '')
      ) order by a.orden)
      from privado.armas a
    ),
    'personaje', p.personaje,
    'personajes', (
      select jsonb_agg(jsonb_build_object(
        'clave', c.clave, 'logro', coalesce(c.logro, ''), 'meta', c.meta,
        'llevas', least(privado.llevas(p, c.logro), c.meta),
        'ganada', privado.llevas(p, c.logro) >= c.meta
      ) order by c.orden)
      from privado.personajes c
    ),
    'camuflajes', (
      select jsonb_agg(jsonb_build_object(
        'clave', k.clave, 'logro', k.logro, 'meta', k.meta,
        'llevas', least(privado.llevas(p, k.logro), k.meta),
        'ganada', privado.llevas(p, k.logro) >= k.meta
      ) order by k.orden)
      from privado.camuflajes k
    )
  )
  from public.progreso_ar p
  where p.jugador_id = jugador;
$$;

-- Con el camuflaje vacío, el arma vuelve a su aspecto original.
create or replace function public.elegir_camuflaje(clave_arma text, clave_camuflaje text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
begin
  if not exists (select 1 from privado.armas where clave = clave_arma) then
    raise exception 'Esa arma no existe.';
  end if;
  insert into public.progreso_ar (jugador_id) values (auth.uid()) on conflict do nothing;

  if coalesce(clave_camuflaje, '') = '' then
    update public.progreso_ar set camuflajes = camuflajes - clave_arma where jugador_id = auth.uid();
  else
    update public.progreso_ar p
    set camuflajes = p.camuflajes || jsonb_build_object(clave_arma, clave_camuflaje)
    from privado.camuflajes k
    where p.jugador_id = auth.uid() and k.clave = clave_camuflaje and privado.llevas(p, k.logro) >= k.meta;
    if not found then
      raise exception 'Todavía no has ganado ese camuflaje.';
    end if;
  end if;
  return privado.progreso(auth.uid());
end;
$$;

-- 3. Salas -------------------------------------------------------------------------

-- Ahora incluye el camuflaje del arma que se ve, para que también lo vean los demás.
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
        'arma', v.arma, 'camuflaje', coalesce(g.camuflajes ->> v.arma, ''),
        'personaje', coalesce(g.personaje, 'jaguar'),
        'vida', j.vida, 'vidas', j.vidas, 'puesto', j.puesto,
        'bajas', j.bajas, 'revancha', j.revancha
      ) order by j.unido_en), '[]')
      from public.sala_jugadores j
      join public.perfiles p on p.id = j.jugador_id
      left join public.progreso_ar g on g.jugador_id = j.jugador_id
      cross join lateral (
        select case when s.estado = 'jugando' then j.arma else coalesce(g.arma, j.arma) end as arma
      ) v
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

-- 4. Permisos ----------------------------------------------------------------------

revoke all on table privado.camuflajes from public, anon, authenticated;
revoke execute on function public.elegir_camuflaje(text, text) from public, anon, authenticated;
grant execute on function public.elegir_camuflaje(text, text) to authenticated;

notify pgrst, 'reload schema';

commit;
