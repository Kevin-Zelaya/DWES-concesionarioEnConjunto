INSERT INTO "Reservas"
(
    "CodigoRefencia",
    "ClienteId",
    "TrabajadorId",
    "Categoria",
    "VehiculoId",
    "FechaCreacion",
    "FechaRecogida",
    "FechaDevolucion",
    "FechaExpiracionPago",
    "Estado",
    "PrecioTotal",
    "Notas"
)
VALUES
(
    'TEST20',
    1,
    1,
    'Descapotable',
    'LaUeNB3e9fb',
    NOW(),
    '2026-11-18 10:00:00+00',
    '2026-11-21 10:00:00+00',
    '2026-11-23 10:00:00+00',
    'Pendiente',
    105.00,
    'Reserva de prueba para BackgroundService'
)
RETURNING *;