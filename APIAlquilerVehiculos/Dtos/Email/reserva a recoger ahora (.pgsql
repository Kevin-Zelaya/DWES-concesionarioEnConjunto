WITH nueva_reserva AS (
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
        'TEST22',
        1,
        1,
        0, -- Sedan
        '18OWq5Pj9g2',
        NOW(),
        NOW(),
        NOW() + INTERVAL '1 day',
        NOW() - INTERVAL '1 day',
        1, -- Confirmada
        63.00,
        'Reserva de prueba para comprobar recogida en el momento actual'
    )
    RETURNING "Id"
)
INSERT INTO "Lineas"
(
    "ReservaId",
    "Tipo",
    "Concepto",
    "Cantidad",
    "PrecioUnitario",
    "TipoPrecio",
    "Subtotal"
)
SELECT "Id", 'Vehiculo', 'Alquiler Toyota Corolla', 1, 45.00, 'Diario', 45.00
FROM nueva_reserva

UNION ALL

SELECT "Id", 'Poliza', 'Todo riesgo', 1, 18.00, 'Diario', 18.00
FROM nueva_reserva;