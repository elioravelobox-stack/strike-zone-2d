-- JuegoAR 14: en el Modo real se registra con la cámara cómo va vestido cada uno, para saber a quién le dan.
-- Va después de 13_armas_y_camuflajes.sql. No toca las tablas del juego web, y las versiones anteriores siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.

begin;

-- 1. Dónde se guarda -----------------------------------------------------------------------

-- Cuánto hay de cada color en su camiseta y en su pantalón (FirmaRopa.cs). No es una foto. Se borra al salir de la sala.
alter table public.sala_jugadores add column if not exists ropa text not null default '';

-- 2. Estado de la sala -----------------------------------------------------------------------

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
    'registra', s.mapa is null,
    'jugadores', (
      select coalesce(jsonb_agg(jsonb_build_object(
        'id', j.jugador_id, 'gamertag', p.gamertag, 'color', j.color, 'equipo', j.equipo,
        'arma', v.arma, 'camuflaje', coalesce(g.camuflajes ->> v.arma, ''),
        'personaje', coalesce(g.personaje, 'jaguar'),
        'vida', j.vida, 'vidas', j.vidas, 'puesto', j.puesto,
        'bajas', j.bajas, 'revancha', j.revancha,
        'chaleco', case when s.estado = 'jugando' then j.chaleco else coalesce(g.chaleco, 'basico') end,
        'blindaje', j.blindaje, 'granadas', j.granadas,
        'arma2', coalesce(j.arma2, ''), 'camuflaje2', j.camuflaje2, 'ropa', j.ropa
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

-- 3. Función que llama la app ----------------------------------------------------------------

-- Quien registra a otro manda lo que midió su cámara. Nadie se registra a sí mismo.
create or replace function public.registrar_ropa(jugador uuid, datos text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  sala uuid;
  s public.salas;
begin
  if datos is null or datos !~ '^([A-Za-z0-9+/]{40}){1,2}$' then
    raise exception 'No se pudo leer la ropa. Inténtalo otra vez.';
  end if;
  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  if sala is null then
    return null;
  end if;

  select * into s from public.salas where id = sala for update;
  if s.mapa is not null or s.estado = 'jugando' then
    raise exception 'La ropa se registra antes de empezar la partida.';
  end if;
  if jugador = yo then
    raise exception 'Tiene que registrarte otro jugador.';
  end if;

  update public.sala_jugadores j set ropa = datos where j.jugador_id = jugador and j.sala_id = sala;
  if not found then
    raise exception 'Ese jugador ya no está en la sala.';
  end if;
  return privado.estado_sala(sala);
end;
$$;

revoke execute on function public.registrar_ropa(uuid, text) from public, anon;
grant execute on function public.registrar_ropa(uuid, text) to authenticated;

commit;
