using APIAlquilerVehiculos.Errors.Common;

namespace APIAlquilerVehiculos.Errors.Usuarios;

public class UsuarioErrors
{
    // 404 Not Found
    public static NotFoundError NotFound(long id) =>
        NotFoundError.FromResource("Usuario", id.ToString());
    
    public static NotFoundError UserNotFound() =>
        NotFoundError.Messagee("Usuario autenticado no encontrado");

    public static ConflictError YaActivo(long id) =>
        ConflictError.Business($"El usuario con id {id} está activo");
}