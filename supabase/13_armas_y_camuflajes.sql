-- JuegoAR 13: ocho armas y seis camuflajes nuevos, y en el Valle nevado vale cualquier fusil de francotirador.
-- Va después de 12_solo_francotirador.sql. No toca las tablas del juego web, y las versiones anteriores siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.

begin;

-- 1. Armas --------------------------------------------------------------------------------

-- El daño debe coincidir con CatalogoArmas.cs. Para cambiar un logro basta con editar su "meta" aquí.
insert into privado.armas (clave, orden, dano, segundos, tope, logro, meta) values
  ('scar',       4,  17,  0.12, 4, 'bajas',     80),
  ('aug',        5,  13,  0.09, 5, 'victorias', 12),
  ('silencioso', 6,  11,  0.08, 5, 'partidas',  20),
  ('mp5',        9,  10,  0.07, 6, 'drones',    60),
  ('vector',     10, 8,   0.05, 8, 'drones',    200),
  ('tactico',    14, 55,  0.45, 2, 'partidas',  35),
  ('awp',        15, 105, 1.1,  2, 'bajas',     150),
  ('pesado',     16, 140, 1.5,  2, 'victorias', 30)
on conflict (clave) do update set
  orden = excluded.orden, dano = excluded.dano, segundos = excluded.segundos,
  tope = excluded.tope, logro = excluded.logro, meta = excluded.meta;

-- En la lista van juntas las del mismo tipo.
update privado.armas a set orden = n.orden
from (values
  ('rifle', 1), ('m4', 2), ('ak47', 3), ('uzi', 7), ('escorpion', 8), ('escopeta', 11), ('aguila', 12), ('francotirador', 13)
) as n (clave, orden)
where a.clave = n.clave;

-- Camuflajes: los seis de antes siguen igual y los que ya se ganaron no se pierden.
insert into privado.camuflajes (clave, orden, logro, meta) values
  ('anima',   7,  'bajas',     60),
  ('rayo',    8,  'drones',    150),
  ('huesos',  9,  'partidas',  40),
  ('nucleo',  10, 'victorias', 15),
  ('eclipse', 11, 'bajas',     200),
  ('vacio',   12, 'victorias', 50)
on conflict (clave) do update set
  orden = excluded.orden, logro = excluded.logro, meta = excluded.meta;

-- 2. Valle nevado -------------------------------------------------------------------------

-- Con qué arma se juega en cada mapa. En el Valle nevado, quien no lleve un fusil de francotirador recibe el de siempre.
create or replace function privado.arma_en(mapa text, suya text)
returns text
language sql
immutable
set search_path = ''
as $$
  select case
    when mapa = 'nevado' and coalesce(suya, '') not in ('francotirador', 'tactico', 'awp', 'pesado') then 'francotirador'
    else suya
  end;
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
  update public.sala_jugadores j
  set vida = 100, bajas = 0, revancha = false, ultimo_impacto = null, visto_en = now(),
    arma = privado.arma_en(
      (select s.mapa from public.salas s where s.id = sala),
      coalesce((select p.arma from public.progreso_ar p where p.jugador_id = j.jugador_id), 'rifle')
    )
  where j.sala_id = sala;
$$;

-- Mientras se espera ya se ve a todos con el arma que van a llevar.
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
    'modo', s.modo,
    'anfitrion_id', s.anfitrion_id,
    'ganador_id', s.ganador_id,
    'ganador_equipo', s.ganador_equipo,
    'jugadores', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', j.jugador_id, 'gamertag', p.gamertag, 'color', j.color, 'equipo', j.equipo,
        'arma', v.arma, 'camuflaje', coalesce(g.camuflajes ->> v.arma, ''),
        'personaje', coalesce(g.personaje, 'jaguar'),
        'vida', j.vida, 'vidas', j.vidas, 'puesto', j.puesto,
        'bajas', j.bajas, 'revancha', j.revancha,
        'chaleco', case when s.estado = 'jugando' then j.chaleco else coalesce(g.chaleco, 'basico') end,
        'blindaje', j.blindaje, 'granadas', j.granadas,
        'arma2', coalesce(j.arma2, ''), 'camuflaje2', j.camuflaje2
      ) order by j.unido_en), '[]')
      from public.sala_jugadores j
      join public.perfiles p on p.id = j.jugador_id
      left join public.progreso_ar g on g.jugador_id = j.jugador_id
      cross join lateral (
        select case when s.estado = 'jugando' then j.arma else privado.arma_en(s.mapa, coalesce(g.arma, j.arma)) end as arma
      ) v
      where j.sala_id = s.id
    ),
    'bajas', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', b.id, 'asesino', b.asesino, 'victima', b.victima
      ) order by b.id), '[]')
      from public.sala_bajas b
      where b.sala_id = s.id and b.ronda = s.ronda
    ),
    'sueltas', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', w.id, 'arma', w.arma, 'camuflaje', w.camuflaje, 'x', w.x, 'y', w.y, 'z', w.z
      ) order by w.id), '[]')
      from public.sala_armas w
      where w.sala_id = s.id and w.ronda = s.ronda and s.estado = 'jugando' and w.caduca > now()
    )
  )
  from public.salas s
  where s.id = sala;
$$;

drop function if exists privado.arma_unica(text);
revoke execute on function privado.arma_en(text, text) from public, anon, authenticated;

commit;
