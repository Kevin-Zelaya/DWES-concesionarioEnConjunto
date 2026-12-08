| Método | Endpoint | Descripción | Roles | Parámetros / Body | Respuestas |
|---|---|---|---|---|---|
| GET | `/api/extras` | Obtener el listado de todos los extras activos | Operario, Responsable, Administrador | Ninguno | 200, 401, 403 |
| GET | `/api/extras/{id}` | Obtener los datos de un extra por su identificador | Operario, Responsable, Administrador | Ruta: `id` (long) | 200, 401, 403, 404 |
| POST | `/api/extras` | Crear un nuevo extra | Administrador | Body: `ExtraCreateRequestDto` | 201, 400, 401, 403, 409 |
| PUT | `/api/extras/{id}` | Actualizar los datos de un extra existente | Administrador | Ruta: `id` (long). Body: `ExtraUpdateRequestDto` | 200, 400, 401, 403, 404, 409 |
| DELETE | `/api/extras/{id}` | Desactivar un extra mediante baja lógica | Administrador | Ruta: `id` (long) | 204, 401, 403, 404 |