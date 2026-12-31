-- JuegoAR 11: deja jugar en el Valle nevado y en los mapas que vengan después, sin tener que pegar otro archivo por cada uno.
-- Va después de 10_chalecos_granadas_y_armas.sql. No toca las tablas del juego web, y las versiones anteriores siguen funcionando.
-- Pegar completo en Supabase > SQL Editor > Run. Se puede ejecutar más de una vez.

begin;

-- Antes solo valían templo, puerto y desierto. La app decide qué mapas tiene; aquí basta con que sea una palabra corta en minúsculas.
do $$
declare
  regla text;
begin
  for regla in
    select c.conname
    from pg_constraint c
    join pg_attribute a on a.attrelid = c.conrelid and a.attnum = any (c.conkey)
    where c.conrelid = 'public.salas'::regclass and c.contype = 'c' and a.attname = 'mapa'
  loop
    execute format('alter table public.salas drop constraint %I', regla);
  end loop;
end;
$$;

alter table public.salas add constraint salas_mapa_check check (mapa ~ '^[a-z]{3,20}$');

commit;
