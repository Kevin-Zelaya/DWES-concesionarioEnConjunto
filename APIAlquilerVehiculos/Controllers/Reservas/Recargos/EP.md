| Método | Endpoint | Descripción | Roles | Parámetros / Body | Respuestas |
|---|---|---|---|---|---|
| GET | `/api/recargos` | Obtener el listado de todos los recargos activos | Operario, Responsable, Administrador | Ninguno | 200, 401, 403 |
| GET | `/api/recargos/{id}` | Obtener los datos de un recargo por su identificador | Operario, Responsable, Administrador | Ruta: `id` (long) | 200, 401, 403, 404 |
| POST | `/api/recargos` | Crear un nuevo recargo | Administrador | Body: `RecargoCreateRequestDto` | 201, 400, 401, 403, 409 |
| PUT | `/api/recargos/{id}` | Actualizar los datos de un recargo existente | Administrador | Ruta: `id` (long). Body: `RecargoUpdateRequestDto` | 200, 400, 401, 403, 404, 409 |
| DELETE | `/api/recargos/{id}` | Desactivar un recargo mediante baja lógica | Administrador | Ruta: `id` (long) | 204, 401, 403, 404 |