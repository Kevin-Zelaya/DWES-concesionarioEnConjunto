using APIAlquilerVehiculos.Dtos.Auth;
using FluentValidation;

namespace APIAlquilerVehiculos.Validators.Auth;

public class UsuarioContrasenaDtoValidator : AbstractValidator<UsuarioContrasenaDto> {

    public UsuarioContrasenaDtoValidator()
    {
        // contraseña fuerte
        RuleFor(x => x.ContraseñaAntigua)
            .Must(c => c.Any(char.IsUpper))
            .WithMessage("La contraseña debe contener al menos una mayúscula.")
            .Must(c => c.Any(char.IsLower))
            .WithMessage("La contraseña debe contener al menos una minúscula.")
            .Must(c => c.Any(char.IsDigit))
            .WithMessage("La contraseña debe contener al menos un número.")
            .Must(c => c.Any(ch => !char.IsLetterOrDigit(ch)))
            .WithMessage("La contraseña debe contener al menos un carácter especial.");
        
        RuleFor(x => x.ContrasenaNueva)
            .Must(c => c.Any(char.IsUpper))
            .WithMessage("La contraseña debe contener al menos una mayúscula.")
            .Must(c => c.Any(char.IsLower))
            .WithMessage("La contraseña debe contener al menos una minúscula.")
            .Must(c => c.Any(char.IsDigit))
            .WithMessage("La contraseña debe contener al menos un número.")
            .Must(c => c.Any(ch => !char.IsLetterOrDigit(ch)))
            .WithMessage("La contraseña debe contener al menos un carácter especial.");
    }
}