| Método | Endpoint | Descripción | Roles | Parámetros / Body | Respuestas |
|---|---|---|---|---|---|

| POST | `/api/reservas` | Crear una nueva reserva | Operario, Responsable | Body: `ReservaCreateRequestDto` | 201, 400, 401, 403, 409 |

| GET | `/api/reservas/{id}` | Obtener los datos de una reserva por su ID | Administrador, Operario, Responsable | Parámetro de ruta: `id` (long) | 200, 401, 403, 404 |

| GET | `/api/reservas/codigo/{codigo}` | Obtener los datos de una reserva por su código de referencia | Administrador, Operario, Responsable | Parámetro de ruta: `codigo` (string) | 200, 401, 403, 404 |

| GET | `/api/reservas/all` | Obtener el listado completo de reservas | Operario, Administrador, Responsable | Ninguno | 200, 401, 403 |

| GET | `/api/reservas` | Obtener reservas paginadas | Operario, Mecánico, Responsable | Query: `pageNumber` (int, por defecto 1), `pageSize` (int, por defecto 5) | 200, 400, 401, 403 |

| GET | `/api/reservas/cliente/{id}` | Obtener las reservas paginadas de un cliente | Cliente, Operario, Responsable | Ruta: `id` (long). Query: `pageNumber` (int, por defecto 1), `pageSize` (int, por defecto 5) | 200, 400, 401, 403 |

| GET | `/api/reservas/trabajador/{id}` | Obtener las reservas paginadas asignadas a un trabajador | Operario, Mecánico, Responsable | Ruta: `id` (long). Query: `pageNumber` (int, por defecto 1), `pageSize` (int, por defecto 5) | 200, 400, 401, 403 |

| GET | `/api/reservas/me` | Obtener las reservas del cliente autenticado de forma paginada | Cliente | Query: `pageNumber` (int, por defecto 1), `pageSize` (int, por defecto 5) | 200, 400, 401, 403 |

| GET | `/api/reservas/me/{id}` | Obtener una reserva por ID perteneciente al cliente autenticado | Cliente | Ruta: `id` (long) | 200, 401, 403, 404 |

| GET | `/api/reservas/me/codigo/{codigo}` | Obtener una reserva por código de 
referencia perteneciente al cliente autenticado | Cliente | Ruta: `codigo` (string) | 200, 401, 403, 404 |

| PATCH | `/api/reservas/{codigo}/nota` | Actualizar las notas de una reserva | Operario, Responsable | Ruta: `codigo` (string). Body: `ReservaUpdateNotaRequestDto` | 200, 401, 403, 404 |