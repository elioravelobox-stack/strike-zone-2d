-- JuegoAR: permisos, RLS y funciones para registro y amigos.
-- La misma base sirve a la app de Unity y al juego web (index.html).
-- Parte de las tablas perfiles(id, gamertag, estado_online) y amigos(id, usuario_id, amigo_id, estado).
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.
-- Va en una transacción: si algo falla, no se aplica nada.

begin;

-- 1. Reglas de datos --------------------------------------------------------

alter table public.perfiles
  add column if not exists ultima_conexion timestamptz not null default now();

update public.perfiles set estado_online = false where estado_online is null;
alter table public.perfiles
  alter column estado_online set default false,
  alter column estado_online set not null;

alter table public.perfiles drop constraint if exists perfiles_gamertag_formato;
alter table public.perfiles add constraint perfiles_gamertag_formato
  check (gamertag ~ '^[A-Za-z0-9_]{3,16}$');

-- "Elior" y "elior" cuentan como el mismo gamertag.
create unique index if not exists perfiles_gamertag_sin_mayusculas
  on public.perfiles (lower(gamertag));

-- Al borrar un usuario en Authentication se borran su perfil y sus amistades.
alter table public.perfiles drop constraint if exists perfiles_id_fkey;
alter table public.perfiles add constraint perfiles_id_fkey
  foreign key (id) references auth.users (id) on delete cascade;

-- En "amigos", usuario_id es quien envía la solicitud y amigo_id quien la recibe.
alter table public.amigos drop constraint if exists amigos_usuario_id_fkey;
alter table public.amigos add constraint amigos_usuario_id_fkey
  foreign key (usuario_id) references public.perfiles (id) on delete cascade;

alter table public.amigos drop constraint if exists amigos_amigo_id_fkey;
alter table public.amigos add constraint amigos_amigo_id_fkey
  foreign key (amigo_id) references public.perfiles (id) on delete cascade;

-- Antes toda amistad nacía aceptada. Ahora nace pendiente; las que ya existen no cambian.
alter table public.amigos
  alter column usuario_id set not null,
  alter column amigo_id set not null,
  alter column estado set default 'pendiente',
  alter column estado set not null;

alter table public.amigos drop constraint if exists amigos_estado_valido;
alter table public.amigos add constraint amigos_estado_valido
  check (estado in ('pendiente', 'aceptado', 'bloqueado'));

alter table public.amigos drop constraint if exists amigos_no_a_si_mismo;
alter table public.amigos add constraint amigos_no_a_si_mismo
  check (usuario_id <> amigo_id);

-- El UNIQUE original permitía A->B y B->A a la vez. Esto deja una fila por pareja.
create unique index if not exists amigos_pareja_unica
  on public.amigos (least(usuario_id, amigo_id), greatest(usuario_id, amigo_id));

create index if not exists amigos_amigo_id_idx on public.amigos (amigo_id);

create schema if not exists privado;
revoke all on schema privado from public, anon, authenticated;

-- Toda solicitud enviada por un jugador nace pendiente, aunque la app pida 'aceptado'
-- (el juego web lo hace). Así nadie se agrega como amigo sin permiso del otro.
create or replace function privado.solicitud_pendiente()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  if current_user = 'authenticated' then
    new.estado := 'pendiente';
  end if;
  return new;
end;
$$;

create or replace trigger solicitud_nace_pendiente
  before insert on public.amigos
  for each row execute function privado.solicitud_pendiente();

-- 2. El perfil se crea junto con la cuenta ----------------------------------
-- Si el gamertag ya existe, el registro completo falla y no queda una cuenta sin perfil.

create or replace function privado.crear_perfil()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
  insert into public.perfiles (id, gamertag)
  values (
    new.id,
    coalesce(
      new.raw_user_meta_data ->> 'gamertag',
      'jugador_' || substr(replace(new.id::text, '-', ''), 1, 8)
    )
  );
  return new;
end;
$$;

revoke execute on function privado.crear_perfil() from public;

create or replace trigger crear_perfil_al_registrarse
  after insert on auth.users
  for each row execute function privado.crear_perfil();

-- Cuentas creadas antes de este script que no tengan perfil.
insert into public.perfiles (id, gamertag)
select u.id, 'jugador_' || substr(replace(u.id::text, '-', ''), 1, 8)
from auth.users u
where not exists (select 1 from public.perfiles p where p.id = u.id);

-- 3. Permisos: solo lo que usa la app ---------------------------------------

revoke all on table public.perfiles, public.amigos from anon, authenticated;

grant select on table public.perfiles to authenticated;
grant update (estado_online, ultima_conexion) on table public.perfiles to authenticated;

-- Progreso que guarda el juego web, si esas columnas existen.
do $$
declare
  c text;
begin
  for c in
    select column_name from information_schema.columns
    where table_schema = 'public' and table_name = 'perfiles'
      and column_name in ('arma_equipada', 'traje_equipado', 'bajas')
  loop
    execute format('grant update (%I) on table public.perfiles to authenticated', c);
  end loop;
end;
$$;

grant select, insert, delete on table public.amigos to authenticated;
grant update (estado) on table public.amigos to authenticated;

grant all on table public.perfiles, public.amigos to service_role;

-- 4. Row Level Security -----------------------------------------------------

-- Quita las políticas "Acceso total", que dejaban leer y borrar todo sin iniciar sesión.
do $$
declare
  p record;
begin
  for p in
    select policyname, tablename from pg_policies
    where schemaname = 'public' and tablename in ('perfiles', 'amigos')
  loop
    execute format('drop policy %I on public.%I', p.policyname, p.tablename);
  end loop;

  -- Tabla de la primera versión: ya no se usa. Se cierra, no se borra.
  if to_regclass('public.amistades') is not null then
    revoke all on table public.amistades from anon, authenticated;
    alter table public.amistades enable row level security;
  end if;
end;
$$;

alter table public.perfiles enable row level security;
alter table public.amigos enable row level security;

create policy "jugadores ven perfiles" on public.perfiles
  for select to authenticated
  using (true);

create policy "cada quien actualiza su presencia" on public.perfiles
  for update to authenticated
  using (id = (select auth.uid()))
  with check (id = (select auth.uid()));

create policy "ver mis amistades" on public.amigos
  for select to authenticated
  using ((select auth.uid()) in (usuario_id, amigo_id));

create policy "enviar solicitudes propias" on public.amigos
  for insert to authenticated
  with check (usuario_id = (select auth.uid()));

-- Solo quien recibe la solicitud puede aceptarla o bloquear.
create policy "responder solicitudes recibidas" on public.amigos
  for update to authenticated
  using (amigo_id = (select auth.uid()))
  with check (amigo_id = (select auth.uid()));

-- Ambos pueden borrar, pero un bloqueado no puede borrar su bloqueo.
create policy "borrar mis amistades" on public.amigos
  for delete to authenticated
  using (
    amigo_id = (select auth.uid())
    or (usuario_id = (select auth.uid()) and estado <> 'bloqueado')
  );

-- 5. Funciones que llama Unity ----------------------------------------------

-- Se usa antes de registrarse (sin sesión), por eso es SECURITY DEFINER.
-- Solo devuelve true/false.
create or replace function public.gamertag_disponible(nombre text)
returns boolean
language sql
stable
security definer
set search_path = ''
as $$
  select not exists (
    select 1 from public.perfiles p where lower(p.gamertag) = lower(nombre)
  );
$$;

-- Marca al jugador como conectado. La hora la pone el servidor, no el teléfono.
create or replace function public.latido(conectado boolean)
returns void
language sql
security invoker
set search_path = ''
as $$
  update public.perfiles
  set estado_online = conectado, ultima_conexion = now()
  where id = (select auth.uid());
$$;

-- Amigos y solicitudes en filas planas. "en_linea" exige un latido reciente:
-- así un jugador no queda conectado para siempre si se le cierra la app.
create or replace function public.mis_amigos()
returns table (
  amistad_id uuid,
  estado text,
  recibida boolean,
  jugador_id uuid,
  gamertag text,
  en_linea boolean
)
language sql
stable
security invoker
set search_path = ''
as $$
  select
    a.id,
    a.estado,
    a.amigo_id = (select auth.uid()),
    p.id,
    p.gamertag,
    a.estado = 'aceptado'
      and p.estado_online
      and p.ultima_conexion > now() - interval '90 seconds'
  from public.amigos a
  join public.perfiles p
    on p.id = case
      when a.usuario_id = (select auth.uid()) then a.amigo_id
      else a.usuario_id
    end
  where (select auth.uid()) in (a.usuario_id, a.amigo_id)
    and a.estado <> 'bloqueado'
  order by lower(p.gamertag);
$$;

revoke execute on function public.gamertag_disponible(text) from public, anon, authenticated;
revoke execute on function public.latido(boolean) from public, anon, authenticated;
revoke execute on function public.mis_amigos() from public, anon, authenticated;

grant execute on function public.gamertag_disponible(text) to anon, authenticated;
grant execute on function public.latido(boolean) to authenticated;
grant execute on function public.mis_amigos() to authenticated;

notify pgrst, 'reload schema';

commit;
