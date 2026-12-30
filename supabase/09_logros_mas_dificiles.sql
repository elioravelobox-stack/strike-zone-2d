-- JuegoAR 09: solo 4 personajes y 2 armas desde el principio, todos los camuflajes bloqueados y logros más difíciles.
-- Va después de 08_militares_y_armas.sql. No toca las tablas del juego web, y las versiones anteriores del juego siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez: la cuenta solo vuelve a cero la primera.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Lo que hay que hacer para ganar cada cosa ---------------------------------------
-- Para cambiar un logro basta con editar su número aquí y volver a ejecutar el archivo.

update privado.personajes p set logro = n.logro, meta = n.meta
from (values
  ('jaguar',    null,        0),   -- Tormenta
  ('kitsune',   null,        0),   -- Polilla
  ('minotauro', null,        0),   -- Eclipse
  ('anubis',    null,        0),   -- Ámbar
  ('valquiria', 'victorias', 10),  -- Vitral
  ('oni',       'bajas',     75),  -- Panal
  ('kraken',    'partidas',  25),  -- Marea
  ('parca',     'victorias', 20),  -- Parca
  ('gorgona',   'drones',    200), -- Micelio
  ('golem',     'partidas',  50),  -- Geoda
  ('fenix',     'victorias', 30)   -- Engranaje
) as n (clave, logro, meta)
where p.clave = n.clave;

update privado.armas a set logro = n.logro, meta = n.meta
from (values
  ('rifle',         null,        0),
  ('uzi',           null,        0),
  ('escopeta',      'partidas',  8),
  ('ak47',          'bajas',     20),
  ('m4',            'victorias', 8),
  ('escorpion',     'drones',    100),
  ('aguila',        'bajas',     50),
  ('francotirador', 'victorias', 15)
) as n (clave, logro, meta)
where a.clave = n.clave;

update privado.camuflajes c set logro = n.logro, meta = n.meta
from (values
  ('jade',      'drones',    75),
  ('obsidiana', 'partidas',  15),
  ('hielo',     'victorias', 5),
  ('magma',     'bajas',     35),
  ('dragon',    'bajas',     100),
  ('galaxia',   'victorias', 25)
) as n (clave, logro, meta)
where c.clave = n.clave;

-- 2. Todos empiezan de nuevo ----------------------------------------------------------

-- Los totales de cada jugador no se borran: se apunta por cuánto iban, y los logros cuentan desde ahí.
-- Para devolver a todos lo que tenían: update public.progreso_ar set desde = '{}';
do $$
begin
  if not exists (
    select 1 from information_schema.columns
    where table_schema = 'public' and table_name = 'progreso_ar' and column_name = 'desde'
  ) then
    alter table public.progreso_ar add column desde jsonb not null default '{}';
    update public.progreso_ar set
      desde = jsonb_build_object('drones', drones, 'partidas', partidas, 'bajas', bajas, 'victorias', victorias),
      -- Quien llevaba puesto algo que ahora está bloqueado vuelve a lo básico.
      arma = case when arma in ('rifle', 'uzi') then arma else 'rifle' end,
      personaje = case when personaje in ('jaguar', 'kitsune', 'minotauro', 'anubis') then personaje else 'jaguar' end,
      camuflajes = '{}';
  end if;
end;
$$;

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
  end - coalesce((p.desde ->> logro)::integer, 0);
$$;

commit;
