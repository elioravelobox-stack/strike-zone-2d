-- JuegoAR 12: en el Valle nevado todos juegan solo con el francotirador, aunque todavía no lo hayan ganado.
-- Va después de 11_mapas_nuevos.sql. No toca las tablas del juego web, y las versiones anteriores siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.

begin;

-- El arma obligatoria de cada mapa. Vacío: cada uno juega con la suya.
create or replace function privado.arma_unica(mapa text)
returns text
language sql
immutable
set search_path = ''
as $$
  select case mapa when 'nevado' then 'francotirador' end;
$$;

-- Cada uno empieza la ronda con la del mapa o, si no tiene, con la que lleva equipada.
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
    arma = coalesce(
      privado.arma_unica((select s.mapa from public.salas s where s.id = sala)),
      (select p.arma from public.progreso_ar p where p.jugador_id = j.jugador_id),
      'rifle'
    )
  where j.sala_id = sala;
$$;

-- Mientras se espera ya se ve a todos con el arma del mapa.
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
        select case when s.estado = 'jugando' then j.arma else coalesce(privado.arma_unica(s.mapa), g.arma, j.arma) end as arma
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

revoke execute on function privado.arma_unica(text) from public, anon, authenticated;

commit;
