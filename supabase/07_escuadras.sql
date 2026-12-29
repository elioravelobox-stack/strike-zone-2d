-- Escuadras en los mapas (hasta 5 contra 5) e invitaciones a cualquiera que esté conectado.
-- Se ejecuta una sola vez, después de 06_camuflajes.sql. Si se repite, no cambia nada.
-- Las versiones anteriores de la app siguen funcionando: a ellas no se les enseñan las salas de escuadras.

begin;

-- 1. Datos -------------------------------------------------------------------------

alter table public.salas
  add column if not exists modo text not null default 'todos' check (modo in ('todos', 'escuadras')),
  add column if not exists ganador_equipo text check (ganador_equipo in ('azul', 'rojo'));

-- En una sala de escuadras, el color de la camiseta es el de la escuadra.
alter table public.sala_jugadores
  add column if not exists equipo text check (equipo in ('azul', 'rojo'));

alter table public.sala_jugadores drop constraint if exists sala_jugadores_sala_id_color_key;
create unique index if not exists sala_jugadores_color_unico
  on public.sala_jugadores (sala_id, color) where equipo is null;

-- Para que el aviso lleve el nombre de quien invita, que puede ser cualquiera de la sala.
alter table public.sala_invitados
  add column if not exists invitador uuid references public.perfiles (id) on delete set null;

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

-- Los puestos dicen dónde empieza cada uno: del 0 al 4, el lado azul; del 5 al 9, el rojo.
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
    select jugador_id, row_number() over (partition by equipo order by random()) - 1
      + case when equipo = 'rojo' then 5 else 0 end as puesto
    from public.sala_jugadores where sala_id = new.id
  ) r
  where j.jugador_id = r.jugador_id;
  update public.salas set ganador_equipo = null where id = new.id and ganador_equipo is not null;
  return null;
end;
$$;

-- La escuadra con menos gente, o la azul si están iguales.
create or replace function privado.escuadra_libre(sala uuid)
returns text
language sql
stable
security definer
set search_path = ''
as $$
  select case when count(*) filter (where equipo = 'rojo') < count(*) filter (where equipo = 'azul') then 'rojo' else 'azul' end
  from public.sala_jugadores where sala_id = sala;
$$;

create or replace function privado.color_libre(sala uuid)
returns text
language sql
stable
security definer
set search_path = ''
as $$
  select c from unnest(array['rojo', 'azul', 'verde', 'amarillo', 'blanco', 'negro']) with ordinality t(c, n)
  where not exists (select 1 from public.sala_jugadores j where j.sala_id = sala and j.color = c)
  order by n limit 1;
$$;

-- Por escuadras acaba cuando a una no le queda nadie en pie, y gana toda la otra, también los caídos.
create or replace function privado.revisar_sala(sala uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  s public.salas;
  total integer;
  bandos integer;
  listos integer;
begin
  select * into s from public.salas where id = sala;
  select count(*), count(distinct coalesce(equipo, jugador_id::text)) filter (where vida > 0),
    count(*) filter (where revancha)
  into total, bandos, listos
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

  if s.estado = 'jugando' and bandos <= 1 then
    update public.salas set estado = 'terminada',
      ganador_id = (
        select jugador_id from public.sala_jugadores where sala_id = sala and vida > 0 order by bajas desc, unido_en limit 1
      ),
      ganador_equipo = (
        select equipo from public.sala_jugadores where sala_id = sala and vida > 0 limit 1
      )
    where id = sala
    returning * into s;

    insert into public.progreso_ar as p (jugador_id, partidas, victorias)
    select jugador_id, 1, (vida > 0 or coalesce(equipo = s.ganador_equipo, false))::integer
    from public.sala_jugadores where sala_id = sala
    on conflict (jugador_id) do update
    set partidas = p.partidas + 1, victorias = p.victorias + excluded.victorias;
  elsif s.estado = 'terminada' and (total = 1 or s.modo = 'escuadras' and listos = total and not exists (
    select 1 from public.sala_jugadores a join public.sala_jugadores b on b.sala_id = a.sala_id
    where a.sala_id = sala and a.equipo = 'azul' and b.equipo = 'rojo'
  )) then
    -- No queda con quién jugar: vuelve a esperar jugadores.
    update public.salas set estado = 'espera', ganador_id = null, ganador_equipo = null where id = sala;
    update public.sala_jugadores set vida = 100, bajas = 0, revancha = false where sala_id = sala;
  elsif s.estado = 'terminada' and listos = total then
    perform privado.comenzar(sala);
  end if;
end;
$$;

-- 3. Funciones que llama la app ----------------------------------------------------

create or replace function public.crear_partida_mapa(mapa_elegido text, modo_elegido text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  sala uuid;
begin
  sala := (public.crear_sala('rojo') ->> 'id')::uuid;
  update public.salas set mapa = mapa_elegido, modo = modo_elegido where id = sala;
  if modo_elegido = 'escuadras' then
    update public.sala_jugadores set equipo = 'azul', color = 'azul' where sala_id = sala;
  end if;
  return privado.estado_sala(sala);
end;
$$;

-- El anfitrión puede cambiar de modo mientras espera: se reparten las escuadras, o los colores.
create or replace function public.elegir_modo(modo_elegido text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  sala uuid;
  uno record;
begin
  select id into sala from public.salas
  where anfitrion_id = auth.uid() and estado <> 'jugando' and mapa is not null for update;
  if sala is null then
    raise exception 'Solo quien creó la sala puede elegir el modo.';
  end if;
  if modo_elegido = 'todos' and (select count(*) from public.sala_jugadores where sala_id = sala) > 6 then
    raise exception 'Todos contra todos es para 6 jugadores como mucho.';
  end if;

  update public.salas set modo = modo_elegido, ganador_equipo = null where id = sala and modo <> modo_elegido;
  if not found then
    return privado.estado_sala(sala);
  end if;
  if modo_elegido = 'escuadras' then
    update public.sala_jugadores j set equipo = r.equipo, color = r.equipo
    from (
      select jugador_id, case when row_number() over (order by unido_en) % 2 = 1 then 'azul' else 'rojo' end as equipo
      from public.sala_jugadores where sala_id = sala
    ) r
    where j.jugador_id = r.jugador_id;
  else
    -- Uno a uno, para que dos no se queden un momento con el mismo color.
    for uno in select jugador_id from public.sala_jugadores where sala_id = sala order by unido_en loop
      update public.sala_jugadores set equipo = null, color = (
        select c from unnest(array['rojo', 'azul', 'verde', 'amarillo', 'blanco', 'negro']) with ordinality t(c, n)
        where not exists (select 1 from public.sala_jugadores o where o.sala_id = sala and o.equipo is null and o.color = c)
        order by n limit 1
      ) where jugador_id = uno.jugador_id;
    end loop;
  end if;
  return privado.estado_sala(sala);
end;
$$;

-- Pasarse a la otra escuadra mientras se espera, si queda sitio.
create or replace function public.cambiar_escuadra()
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo public.sala_jugadores;
  otra text;
begin
  select * into yo from public.sala_jugadores where jugador_id = auth.uid();
  perform 1 from public.salas where id = yo.sala_id and modo = 'escuadras' and estado <> 'jugando' for update;
  if not found then
    return privado.estado_sala(yo.sala_id);
  end if;
  otra := case when yo.equipo = 'azul' then 'rojo' else 'azul' end;
  if (select count(*) from public.sala_jugadores where sala_id = yo.sala_id and equipo = otra) >= 5 then
    raise exception 'Esa escuadra ya está completa.';
  end if;
  update public.sala_jugadores set equipo = otra, color = otra where jugador_id = yo.jugador_id;
  return privado.estado_sala(yo.sala_id);
end;
$$;

-- Entra quien es amigo de alguien de la sala, o quien recibió una invitación.
create or replace function public.entrar_partida_mapa(sala uuid)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  s public.salas;
  bando text;
begin
  if exists (select 1 from public.sala_jugadores where jugador_id = yo and sala_id = sala) then
    return privado.estado_sala(sala);
  end if;
  if not exists (select 1 from public.sala_invitados i where i.sala_id = sala and i.jugador_id = yo) and not exists (
    select 1
    from public.sala_jugadores j
    join public.amigos a
      on (a.usuario_id = yo and a.amigo_id = j.jugador_id)
      or (a.amigo_id = yo and a.usuario_id = j.jugador_id)
    where j.sala_id = sala and a.estado = 'aceptado'
  ) then
    raise exception 'Solo puedes entrar en salas de tus amigos, o si te invitan.';
  end if;
  perform privado.sacar_de_sala(yo);

  -- Con la sala bloqueada, dos que entran a la vez no reciben el mismo sitio.
  select * into s from public.salas where id = sala and mapa is not null for update;
  if s.id is null then
    raise exception 'Esa sala ya no existe.';
  end if;
  if s.estado = 'jugando' then
    raise exception 'La partida ya empezó. Espera a que termine.';
  end if;
  if (select count(*) from public.sala_jugadores j where j.sala_id = sala) >= (case when s.modo = 'escuadras' then 10 else 6 end) then
    raise exception 'La sala está llena.';
  end if;

  if s.modo = 'escuadras' then
    bando := privado.escuadra_libre(sala);
  end if;
  -- Quien llega entre partidas cuenta como listo para la siguiente.
  insert into public.sala_jugadores (jugador_id, sala_id, color, equipo, revancha)
  values (yo, sala, coalesce(bando, privado.color_libre(sala)), bando, s.estado = 'terminada');
  delete from public.sala_invitados where sala_id = sala and jugador_id = yo;
  return privado.estado_sala(sala);
end;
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
  if s.modo = 'escuadras' and (select count(distinct equipo) from public.sala_jugadores where sala_id = s.id) < 2 then
    raise exception 'Hace falta al menos un jugador en cada escuadra.';
  end if;

  perform privado.comenzar(s.id);
  return privado.estado_sala(s.id);
end;
$$;

-- Como antes, pero las balas no hieren a los de la misma escuadra.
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
        and (equipo is null or equipo <> tirador.equipo)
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

-- Salas en las que puedo entrar ahora: las de mis amigos y las de quien me invitó, sea amigo o no.
create or replace function public.salas_disponibles()
returns table (amigo_id uuid, gamertag text, sala_id uuid, colores text[], mapa text, modo text, invitado boolean)
language sql
stable
security definer
set search_path = ''
as $$
  select distinct on (j.jugador_id) j.jugador_id, p.gamertag, j.sala_id,
    array(select otro.color from public.sala_jugadores otro where otro.sala_id = j.sala_id),
    s.mapa, s.modo, i.jugador_id is not null
  from public.sala_jugadores j
  join public.salas s on s.id = j.sala_id
  join public.perfiles p on p.id = j.jugador_id
  -- La invitación la trae quien invitó o, si ya se fue de la sala, quien la creó.
  left join public.sala_invitados i on i.sala_id = s.id and i.jugador_id = auth.uid()
    and j.jugador_id = coalesce(
      (select q.jugador_id from public.sala_jugadores q where q.sala_id = s.id and q.jugador_id = i.invitador), s.anfitrion_id)
  left join public.amigos a on a.estado = 'aceptado'
    and ((a.usuario_id = auth.uid() and a.amigo_id = j.jugador_id) or (a.amigo_id = auth.uid() and a.usuario_id = j.jugador_id))
  where j.jugador_id <> auth.uid()
    and s.estado <> 'jugando'
    and j.visto_en > now() - interval '25 seconds'
    and (a.id is not null or i.jugador_id is not null);
$$;

-- A las versiones anteriores no se les ofrecen las escuadras: no sabrían jugarlas.
create or replace function public.salas_abiertas()
returns table (amigo_id uuid, sala_id uuid, colores text[], mapa text, invitado boolean)
language sql
stable
security definer
set search_path = ''
as $$
  select d.amigo_id, d.sala_id, d.colores, d.mapa, d.invitado
  from public.salas_disponibles() d
  where d.modo = 'todos' and exists (
    select 1 from public.amigos a where a.estado = 'aceptado'
      and ((a.usuario_id = auth.uid() and a.amigo_id = d.amigo_id) or (a.amigo_id = auth.uid() and a.usuario_id = d.amigo_id))
  );
$$;

-- Gente con el juego abierto ahora mismo, para invitarla aunque no sea amiga. Solo se sabe su gamertag.
create or replace function public.jugadores_conectados()
returns table (id uuid, gamertag text)
language sql
stable
security definer
set search_path = ''
as $$
  select p.id, p.gamertag
  from public.perfiles p
  where p.estado_online and p.ultima_conexion > now() - interval '60 seconds' and p.id <> auth.uid()
    and not exists (
      select 1 from public.amigos a where a.estado in ('aceptado', 'bloqueado')
        and ((a.usuario_id = auth.uid() and a.amigo_id = p.id) or (a.amigo_id = auth.uid() and a.usuario_id = p.id))
    )
  order by p.ultima_conexion desc
  limit 50;
$$;

create or replace function public.invitar_a_sala(amigo uuid)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  sala uuid;
begin
  if exists (
    select 1 from public.amigos a where a.estado = 'bloqueado'
      and ((a.usuario_id = yo and a.amigo_id = amigo) or (a.amigo_id = yo and a.usuario_id = amigo))
  ) then
    raise exception 'No puedes invitar a ese jugador.';
  end if;
  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  if (select count(*) from public.sala_invitados i where i.sala_id = sala) >= 30 then
    raise exception 'Ya invitaste a mucha gente a esta sala.';
  end if;
  insert into public.sala_invitados (sala_id, jugador_id, invitador)
  select sala, amigo, yo where sala is not null
  on conflict (sala_id, jugador_id) do update set invitador = excluded.invitador;
end;
$$;

-- 4. Permisos ----------------------------------------------------------------------

revoke execute on function privado.escuadra_libre(uuid), privado.color_libre(uuid) from public, anon, authenticated;
revoke execute on function
  public.crear_partida_mapa(text, text), public.elegir_modo(text), public.cambiar_escuadra(),
  public.entrar_partida_mapa(uuid), public.salas_disponibles(), public.jugadores_conectados()
  from public, anon, authenticated;
grant execute on function
  public.crear_partida_mapa(text, text), public.elegir_modo(text), public.cambiar_escuadra(),
  public.entrar_partida_mapa(uuid), public.salas_disponibles(), public.jugadores_conectados()
  to authenticated;

notify pgrst, 'reload schema';

commit;
