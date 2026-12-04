using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace APIAlquilerVehiculos.Dtos.Auth;

public record RecuperarContrasenaDto(
    
    [property: JsonPropertyName("email")]
    [Required(ErrorMessage = "El email es obligatorio")] 
    [EmailAddress(ErrorMessage = "El formato del email no es válido")] 
    [MaxLength(255, ErrorMessage = "El email no puede superar los 255 caracteres")] 
    string Email
    );