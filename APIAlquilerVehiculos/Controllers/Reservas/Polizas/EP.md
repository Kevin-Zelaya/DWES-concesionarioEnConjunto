| Método | Endpoint | Descripción | Roles | Parámetros / Body | Respuestas |
|---|---|---|---|---|---|
| GET | `/api/polizas` | Obtener el listado de todas las pólizas activas | Operario, Responsable, Administrador | Ninguno | 200, 401, 403 |
| GET | `/api/polizas/{id}` | Obtener los datos de una póliza por su identificador | Operario, Responsable, Administrador | Ruta: `id` (long) | 200, 401, 403, 404 |
| POST | `/api/polizas` | Crear una nueva póliza | Administrador | Body: `PolizaCreateRequestDto` | 201, 400, 401, 403, 409 |
| PUT | `/api/polizas/{id}` | Actualizar los datos de una póliza existente | Administrador | Ruta: `id` (long). Body: `PolizaUpdateRequestDto` | 200, 400, 401, 403, 404, 409 |
| DELETE | `/api/polizas/{id}` | Desactivar una póliza mediante baja lógica | Administrador | Ruta: `id` (long) | 204, 401, 403, 404 |