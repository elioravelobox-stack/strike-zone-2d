-- JuegoAR: personajes que se eligen aparte del arma y se ganan con logros.
-- Requiere 01, 02 y 03. No toca las tablas del juego web, y las versiones anteriores de la app siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Tablas ------------------------------------------------------------------

-- Para cambiar un logro basta con editar su "meta" aquí.
create table if not exists privado.personajes (
  clave text primary key,
  orden integer not null,
  logro text check (logro in ('drones', 'partidas', 'bajas', 'victorias')),
  meta integer not null default 0
);

insert into privado.personajes (clave, orden, logro, meta) values
  ('jaguar',    1, null,        0),
  ('kitsune',   2, 'drones',    15),
  ('minotauro', 3, 'partidas',  3),
  ('anubis',    4, 'bajas',     5),
  ('valquiria', 5, 'victorias', 3),
  ('oni',       6, 'bajas',     25),
  ('kraken',    7, 'partidas',  15),
  ('parca',     8, 'victorias', 10)
on conflict (clave) do update set
  orden = excluded.orden, logro = excluded.logro, meta = excluded.meta;

-- Antes cada arma traía su personaje: la primera vez, cada quien conserva el que estaba usando.
do $$
begin
  if not exists (
    select 1 from information_schema.columns
    where table_schema = 'public' and table_name = 'progreso_ar' and column_name = 'personaje'
  ) then
    alter table public.progreso_ar add column personaje text not null default 'jaguar';
    update public.progreso_ar set personaje = case arma
      when 'uzi' then 'kitsune'
      when 'escopeta' then 'minotauro'
      when 'ak47' then 'anubis'
      when 'm4' then 'valquiria'
      else 'jaguar'
    end;
  end if;
end;
$$;

-- 2. Progreso y elección --------------------------------------------------------

-- Ahora incluye los personajes, con la misma forma que las armas.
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
    ),
    'personaje', p.personaje,
    'personajes', (
      select jsonb_agg(jsonb_build_object(
        'clave', c.clave, 'logro', coalesce(c.logro, ''), 'meta', c.meta,
        'llevas', least(privado.llevas(p, c.logro), c.meta),
        'ganada', privado.llevas(p, c.logro) >= c.meta
      ) order by c.orden)
      from privado.personajes c
    )
  )
  from public.progreso_ar p
  where p.jugador_id = jugador;
$$;

create or replace function public.elegir_personaje(clave_personaje text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.progreso_ar (jugador_id) values (auth.uid()) on conflict do nothing;
  update public.progreso_ar p set personaje = clave_personaje
  from privado.personajes c
  where p.jugador_id = auth.uid() and c.clave = clave_personaje and privado.llevas(p, c.logro) >= c.meta;
  if not found then
    raise exception 'Todavía no has ganado ese personaje.';
  end if;
  return privado.progreso(auth.uid());
end;
$$;

-- 3. Salas -------------------------------------------------------------------------

-- Ahora incluye el personaje. Mientras se espera se ve el arma que cada uno lleva puesta; durante la partida,
-- aquella con la que empezó, que es la que decide el daño.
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
        'arma', case when s.estado = 'jugando' then j.arma else coalesce(g.arma, j.arma) end,
        'personaje', coalesce(g.personaje, 'jaguar'),
        'vida', j.vida, 'bajas', j.bajas, 'revancha', j.revancha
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

-- 4. Permisos ----------------------------------------------------------------------

revoke all on table privado.personajes from public, anon, authenticated;
revoke execute on function public.elegir_personaje(text) from public, anon, authenticated;
grant execute on function public.elegir_personaje(text) to authenticated;

notify pgrst, 'reload schema';

commit;
