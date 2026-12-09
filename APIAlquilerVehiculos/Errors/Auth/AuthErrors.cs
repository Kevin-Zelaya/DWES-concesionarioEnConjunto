using APIAlquilerVehiculos.Errors.Common;

namespace APIAlquilerVehiculos.Errors.Email;

public static class AuthErrors
{
    // 400 Bad Request
    public static ValidationError Validation(IDictionary<string, string[]> errors) =>
        ValidationError.FromFluentValidation(errors);

    public static ValidationError IdentityError(IEnumerable<string> identityErrors) =>
        ValidationError.Create("Error al crear el usuario", new Dictionary<string, string[]>
        {
            { "Identity", identityErrors.ToArray() }
        });
    
    public static ValidationError ValidationPassword(IDictionary<string, string[]> errors) =>
        ValidationError.Passwords(errors);

    // 409 Conflict
    public static ConflictError DuplicateDocument(string documento) =>
        ConflictError.Duplicate("Cliente", documento);

    public static ConflictError DuplicateEmail(string email) =>
        ConflictError.Duplicate("Usuario", email);

    // 401 Unauthorized
    public static UnauthorizedError InvalidCredentials() =>
        UnauthorizedError.InvalidCredentials();
    
    public static UnauthorizedError InvalidPassword() =>
        UnauthorizedError.InvalidPassword();

    public static ForbiddenError InactiveAccount(string message) =>
        ForbiddenError.InactiveAcount(message);

    // 404 Not Found
    public static NotFoundError UserNotFound(long id) =>
        NotFoundError.FromResource("Usuario", id.ToString());

    public static NotFoundError UserNotFound() =>
        NotFoundError.Messagee("Usuario autenticado no encontrado");
    
    public static NotFoundError EmailNotFound() =>
        NotFoundError.Messagee("Este correo no se encuentra registrado");
    
    //500 Internal Error 
    public static InternalError ErrorServer(string message) =>
        InternalError.ErrorServer(message);
    
    
}