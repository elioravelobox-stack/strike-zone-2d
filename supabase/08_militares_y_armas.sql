-- JuegoAR 08: seis soldados y tres armas nuevas. Se puede ejecutar más de una vez.
-- Va después de 07_escuadras.sql. No borra ni cambia nada de lo que ya hay, y las versiones anteriores del juego siguen funcionando.

begin;

-- El daño debe coincidir con CatalogoArmas.cs. Para cambiar un logro basta con editar su "meta" aquí.
insert into privado.armas (clave, orden, dano, segundos, tope, logro, meta) values
  ('escorpion',     6,  9, 0.06, 8, 'drones',    40),
  ('aguila',        7, 34, 0.22, 3, 'bajas',     15),
  ('francotirador', 8, 85, 1.0,  2, 'victorias', 7)
on conflict (clave) do update set
  orden = excluded.orden, dano = excluded.dano, segundos = excluded.segundos,
  tope = excluded.tope, logro = excluded.logro, meta = excluded.meta;

insert into privado.personajes (clave, orden, logro, meta) values
  ('comando',  12, null,        0),
  ('sargento', 13, null,        0),
  ('ranger',   14, 'partidas',  5),
  ('artica',   15, 'drones',    40),
  ('cazadora', 16, 'victorias', 5),
  ('espectro', 17, 'bajas',     40)
on conflict (clave) do update set
  orden = excluded.orden, logro = excluded.logro, meta = excluded.meta;

commit;
