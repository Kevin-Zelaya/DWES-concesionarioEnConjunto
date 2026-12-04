using System.Text.Json.Serialization;

namespace APIAlquilerVehiculos.Dtos.Auth;

public record UsuarioResponseDto (
    long Id,
    string Email, 
    string? Telefono,
    string Rol, 
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? ClienteId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? TrabajadorId,
    DateTime CreatedAt
);