-- JuegoAR 10: chalecos, granadas y armas que quedan en el piso, para las partidas en los mapas.
-- Va después de 09_logros_mas_dificiles.sql. No toca las tablas del juego web, y las versiones anteriores del juego siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Datos -------------------------------------------------------------------------

-- El blindaje se gasta antes que la vida y vuelve entero en cada vida. Debe coincidir con CatalogoChalecos.cs.
-- Para cambiar un logro basta con editar su "meta" aquí y volver a ejecutar el archivo.
create table if not exists privado.chalecos (
  clave text primary key,
  orden integer not null,
  blindaje integer not null,
  -- Qué parte del daño de una granada llega a quien lo lleva.
  granadas double precision not null default 1,
  logro text check (logro in ('drones', 'partidas', 'bajas', 'victorias')),
  meta integer not null default 0
);

insert into privado.chalecos (clave, orden, blindaje, granadas, logro, meta) values
  ('basico',         1, 20, 1,   null,        0),
  ('reforzado',      2, 30, 1,   'partidas',  12),
  ('antiexplosivos', 3, 30, 0.5, 'drones',    150),
  ('pesado',         4, 45, 1,   'bajas',     60),
  ('elite',          5, 50, 0.5, 'victorias', 18)
on conflict (clave) do update set
  orden = excluded.orden, blindaje = excluded.blindaje, granadas = excluded.granadas,
  logro = excluded.logro, meta = excluded.meta;

alter table public.progreso_ar add column if not exists chaleco text not null default 'basico';

alter table public.sala_jugadores
  add column if not exists chaleco text not null default 'basico',
  add column if not exists blindaje integer not null default 0,
  add column if not exists granadas integer not null default 0,
  -- La segunda arma, la que se toma del piso. Se pierde al perder una vida.
  add column if not exists arma2 text,
  add column if not exists camuflaje2 text not null default '';

-- Las armas de los eliminados, que cualquiera puede tomar durante un minuto.
create table if not exists public.sala_armas (
  id bigint generated always as identity primary key,
  sala_id uuid not null references public.salas (id) on delete cascade,
  ronda integer not null,
  arma text not null,
  camuflaje text not null default '',
  x real not null,
  y real not null,
  z real not null,
  caduca timestamptz not null
);
create index if not exists sala_armas_sala on public.sala_armas (sala_id);
alter table public.sala_armas enable row level security;
revoke all on table public.sala_armas from anon, authenticated;
grant all on table public.sala_armas to service_role;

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
    ),
    'chaleco', p.chaleco,
    'chalecos', (
      select jsonb_agg(jsonb_build_object(
        'clave', h.clave, 'logro', coalesce(h.logro, ''), 'meta', h.meta,
        'llevas', least(privado.llevas(p, h.logro), h.meta),
        'ganada', privado.llevas(p, h.logro) >= h.meta
      ) order by h.orden)
      from privado.chalecos h
    )
  )
  from public.progreso_ar p
  where p.jugador_id = jugador;
$$;

create or replace function public.equipar_chaleco(clave_chaleco text)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.progreso_ar (jugador_id) values (auth.uid()) on conflict do nothing;
  update public.progreso_ar p set chaleco = clave_chaleco
  from privado.chalecos h
  where p.jugador_id = auth.uid() and h.clave = clave_chaleco and privado.llevas(p, h.logro) >= h.meta;
  if not found then
    raise exception 'Todavía no has ganado ese chaleco.';
  end if;
  return privado.progreso(auth.uid());
end;
$$;

-- 3. Salas -------------------------------------------------------------------------

-- Ahora incluye el chaleco, el blindaje, las granadas y la segunda arma de cada uno, y las armas que hay en el piso.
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

-- Los puestos dicen dónde empieza cada uno: del 0 al 4, el lado azul; del 5 al 9, el rojo.
-- En los mapas, cada uno sale con su chaleco entero, tres granadas y una sola arma.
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
    protegido_hasta = null,
    chaleco = h.clave,
    blindaje = case when new.mapa is null then 0 else h.blindaje end,
    granadas = case when new.mapa is null then 0 else 3 end,
    arma2 = null,
    camuflaje2 = ''
  from (
    select q.jugador_id, coalesce(g.chaleco, 'basico') as chaleco,
      row_number() over (partition by q.equipo order by random()) - 1
      + case when q.equipo = 'rojo' then 5 else 0 end as puesto
    from public.sala_jugadores q
    left join public.progreso_ar g on g.jugador_id = q.jugador_id
    where q.sala_id = new.id
  ) r
  join privado.chalecos h on h.clave = r.chaleco
  where j.jugador_id = r.jugador_id;
  delete from public.sala_armas where sala_id = new.id;
  update public.salas set ganador_equipo = null where id = new.id and ganador_equipo is not null;
  return null;
end;
$$;

-- Quita daño a alguien, primero del chaleco y después de la vida. Devuelve la vida que le queda, o null si no se le puede herir.
-- Hay que llamarla con la sala bloqueada. "lugar" es donde cae su arma: null si quien dispara tiene una versión anterior.
create or replace function privado.herir(
  s public.salas, autor public.sala_jugadores, victima uuid, dano integer, con_granada boolean, lugar real[], llevaba_segunda boolean
)
returns integer
language plpgsql
security definer
set search_path = ''
as $$
declare
  ahora timestamptz := clock_timestamp();
  v public.sala_jugadores;
  suyo privado.chalecos;
  arma_caida text;
  total integer := dano;
begin
  select * into v from public.sala_jugadores
  where jugador_id = victima and sala_id = s.id and vida > 0 and jugador_id <> autor.jugador_id
    and (protegido_hasta is null or protegido_hasta <= ahora)
    and (equipo is null or equipo <> autor.equipo);
  if v.jugador_id is null then
    return null;
  end if;
  select * into suyo from privado.chalecos where clave = v.chaleco;
  if con_granada then
    total := round(dano * coalesce(suyo.granadas, 1));
  end if;
  v.vida := greatest(v.vida - greatest(total - v.blindaje, 0), 0);
  update public.sala_jugadores set vida = v.vida, blindaje = greatest(blindaje - total, 0) where jugador_id = victima;
  if v.vida > 0 then
    return v.vida;
  end if;

  -- Su arma se queda en el piso un minuto.
  if s.mapa is not null and array_length(lugar, 1) = 3 and lugar[1] between -80 and 80 and lugar[2] between -20 and 40 and lugar[3] between -80 and 80 then
    arma_caida := case when llevaba_segunda then coalesce(v.arma2, v.arma) else v.arma end;
    insert into public.sala_armas (sala_id, ronda, arma, camuflaje, x, y, z, caduca)
    values (
      s.id, s.ronda, arma_caida,
      case when llevaba_segunda and v.arma2 is not null then v.camuflaje2
        else coalesce((select g.camuflajes ->> arma_caida from public.progreso_ar g where g.jugador_id = victima), '') end,
      lugar[1], lugar[2], lugar[3], ahora + interval '60 seconds'
    );
  end if;

  -- Con vidas de reserva reaparece al momento en su sitio, y dos segundos nadie puede herirlo.
  update public.sala_jugadores
  set vidas = vidas - 1,
    vida = case when vidas > 1 then 100 else 0 end,
    blindaje = case when vidas > 1 and s.mapa is not null then coalesce(suyo.blindaje, 0) else 0 end,
    arma2 = null,
    camuflaje2 = '',
    protegido_hasta = case when vidas > 1 then ahora + interval '2 seconds' end
  where jugador_id = victima;
  update public.sala_jugadores set bajas = bajas + 1 where jugador_id = autor.jugador_id;

  insert into public.sala_bajas (sala_id, ronda, asesino, victima)
  select s.id, s.ronda, a.gamertag, b.gamertag
  from public.perfiles a, public.perfiles b
  where a.id = autor.jugador_id and b.id = victima;

  insert into public.progreso_ar as p (jugador_id, bajas) values (autor.jugador_id, 1)
  on conflict (jugador_id) do update set bajas = p.bajas + 1;
  return 0;
end;
$$;

-- 4. Funciones que llama la app ----------------------------------------------------

-- Balas que dieron en alguien. "segunda": con el arma que tomó del piso. "su_segunda": la que llevaba en la mano quien las recibe.
create or replace function public.impactar_con(victima uuid, impactos integer, segunda boolean, lugar real[], su_segunda boolean)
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
  queda integer;
begin
  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  if sala is null then
    return null;
  end if;

  -- El bloqueo ordena los disparos simultáneos: un eliminado ya no puede eliminar a nadie.
  select * into s from public.salas where id = sala for update;
  select * into tirador from public.sala_jugadores where jugador_id = yo and sala_id = sala;
  select * into regla from privado.armas where clave = case when segunda then coalesce(tirador.arma2, tirador.arma) else tirador.arma end;

  if s.estado = 'jugando' and tirador.vida > 0 then
    -- Los impactos que no se gastan se guardan hasta el tope, por si la red retrasa un envío.
    ahora := clock_timestamp();
    desde := greatest(
      coalesce(tirador.ultimo_impacto, '-infinity'),
      ahora - regla.tope * regla.segundos * interval '1 second'
    );
    validos := least(impactos, regla.tope,
      floor(extract(epoch from ahora - desde) / regla.segundos + 0.001)::integer);

    if validos > 0 then
      queda := privado.herir(s, tirador, victima, regla.dano * validos, false, lugar, coalesce(su_segunda, false));
      if queda is not null then
        update public.sala_jugadores set ultimo_impacto = desde + validos * regla.segundos * interval '1 second'
        where jugador_id = yo;
      end if;
      if queda = 0 then
        perform privado.revisar_sala(sala);
      end if;
    end if;
  end if;

  return privado.estado_sala(sala);
end;
$$;

-- La que usan las versiones anteriores: siempre con el arma de salida, y sin decir dónde cayó el otro.
create or replace function public.impactar(victima uuid, impactos integer)
returns jsonb
language sql
security definer
set search_path = ''
as $$
  select public.impactar_con(victima, impactos, false, null, false);
$$;

-- Una granada que acaba de estallar: 50 de daño a cada uno de los que alcanzó. Gasta una aunque no alcance a nadie.
-- "lugares" lleva tres números por cada víctima, y "con_segunda", quiénes tenían en la mano el arma del piso.
create or replace function public.estallar_granada(victimas uuid[], lugares real[], con_segunda uuid[])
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
  cuantas integer := least(coalesce(array_length(victimas, 1), 0), 10);
  cayo boolean := false;
begin
  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  if sala is null then
    return null;
  end if;
  select * into s from public.salas where id = sala for update;
  select * into tirador from public.sala_jugadores where jugador_id = yo and sala_id = sala;

  if s.estado = 'jugando' and s.mapa is not null and tirador.vida > 0 and tirador.granadas > 0 then
    update public.sala_jugadores set granadas = granadas - 1 where jugador_id = yo;
    for i in 1..cuantas loop
      -- Cada uno, una sola vez.
      if victimas[i] = any (victimas[1:i - 1]) then
        continue;
      end if;
      cayo := coalesce(privado.herir(s, tirador, victimas[i], 50, true, lugares[i * 3 - 2:i * 3], victimas[i] = any (coalesce(con_segunda, '{}'))) = 0, false) or cayo;
    end loop;
    if cayo then
      perform privado.revisar_sala(sala);
    end if;
  end if;

  return privado.estado_sala(sala);
end;
$$;

-- Tomar un arma del piso. Si dos llegan a la vez, se la queda el primero. La que ya se había tomado antes se deja en su lugar.
create or replace function public.recoger_arma(suelta bigint)
returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  yo uuid := auth.uid();
  sala uuid;
  s public.salas;
  mio public.sala_jugadores;
  w public.sala_armas;
begin
  select sala_id into sala from public.sala_jugadores where jugador_id = yo;
  if sala is null then
    return null;
  end if;
  select * into s from public.salas where id = sala for update;
  select * into mio from public.sala_jugadores where jugador_id = yo and sala_id = sala;

  if s.estado = 'jugando' and mio.vida > 0 then
    delete from public.sala_armas a
    where a.id = suelta and a.sala_id = sala and a.ronda = s.ronda and a.caduca > now()
      -- La primera sirve siempre, aunque sea igual a la suya. Después, solo una distinta de las dos que lleva.
      and (mio.arma2 is null or a.arma not in (mio.arma, mio.arma2))
    returning * into w;
    if w.id is not null then
      update public.sala_jugadores set arma2 = w.arma, camuflaje2 = w.camuflaje where jugador_id = yo;
      if mio.arma2 is not null then
        insert into public.sala_armas (sala_id, ronda, arma, camuflaje, x, y, z, caduca)
        values (sala, s.ronda, mio.arma2, mio.camuflaje2, w.x, w.y, w.z, now() + interval '60 seconds');
      end if;
    end if;
  end if;

  return privado.estado_sala(sala);
end;
$$;

-- 5. Permisos ----------------------------------------------------------------------

revoke all on table privado.chalecos from public, anon, authenticated;
revoke execute on function
  privado.herir(public.salas, public.sala_jugadores, uuid, integer, boolean, real[], boolean)
  from public, anon, authenticated;
revoke execute on function
  public.equipar_chaleco(text), public.impactar(uuid, integer), public.impactar_con(uuid, integer, boolean, real[], boolean),
  public.estallar_granada(uuid[], real[], uuid[]), public.recoger_arma(bigint)
  from public, anon, authenticated;
grant execute on function
  public.equipar_chaleco(text), public.impactar(uuid, integer), public.impactar_con(uuid, integer, boolean, real[], boolean),
  public.estallar_granada(uuid[], real[], uuid[]), public.recoger_arma(bigint)
  to authenticated;

notify pgrst, 'reload schema';

commit;
