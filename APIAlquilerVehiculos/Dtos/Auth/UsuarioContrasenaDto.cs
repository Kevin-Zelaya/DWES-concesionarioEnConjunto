using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace APIAlquilerVehiculos.Dtos.Auth;

public record UsuarioContrasenaDto
(
    [property: JsonPropertyName("contrasenaAntigua")]
    [Required(ErrorMessage = "La contraseña antigua es obligatoria")] 
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")] 
    [MaxLength(100, ErrorMessage = "La contraseña no puede superar los 100 caracteres")] 
    string ContraseñaAntigua,
    
    [property: JsonPropertyName("contrasenaNueva")]
    [Required(ErrorMessage = "La contraseña nueva es obligatoria")] 
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")] 
    [MaxLength(100, ErrorMessage = "La contraseña no puede superar los 100 caracteres")] 
    string ContrasenaNueva,
    
    [property: JsonPropertyName("confirmarContrasena")]
    [Required(ErrorMessage = "La confirmación de la contraseña es obligatoria")] 
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")] 
    [MaxLength(100, ErrorMessage = "La contraseña no puede superar los 100 caracteres")] 
    string Confirmacion
);