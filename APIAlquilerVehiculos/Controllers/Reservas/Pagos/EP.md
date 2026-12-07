| Método | Endpoint | Descripción | Roles | Parámetros / Body | Respuestas |
|---|---|---|---|---|---|
| POST | `/api/pagos/reserva/{id}` | Realizar un intento de pago mediante tarjeta de crédito para una reserva | Cliente | Ruta: `id` (long). Body: `ProcesarPagoRequestDto` | 201, 400, 401, 403, 404, 409 |