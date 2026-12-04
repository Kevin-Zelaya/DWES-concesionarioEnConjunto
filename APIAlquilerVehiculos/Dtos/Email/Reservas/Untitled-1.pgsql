INSERT INTO "Reservas" (
    "ClienteId",
    "TrabajadorId",
    "Categoria",
    "VehiculoId",
    "FechaRecogida",
    "FechaDevolucion",
    "Estado",
    "PrecioTotal",
    "Notas"
)
SELECT
    (SELECT "Id" FROM "Clientes" LIMIT 1),
    (SELECT "Id" FROM "Trabajadores" LIMIT 1),
    r."Categoria",
    r."VehiculoId",
    r."FechaRecogida" - INTERVAL '1 hour',
    r."FechaRecogida" + INTERVAL '2 hours',
    'Pendiente',
    100.00,
    'PRUEBA SOLAPAMIENTO'
FROM "Reservas" r
WHERE r."FechaRecogida" > NOW()
  AND r."Estado" IN ('Pendiente', 'Confirmada')
LIMIT 1;