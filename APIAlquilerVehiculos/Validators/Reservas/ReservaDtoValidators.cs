using FluentValidation;

public class CreateReservaRequestDtoValidator
    : AbstractValidator<ReservaCreateRequestDto>
{
    public CreateReservaRequestDtoValidator()
    {
        RuleFor(x => x.ClienteId)
            .GreaterThan(0)
            .WithMessage("El cliente es obligatorio.");

        RuleFor(x => x.VehiculoId)
            .NotEmpty()
            .WithMessage("El vehículo es obligatorio.");

        RuleFor(x => x.FechaRecogida)
            .NotEmpty()
            .WithMessage("La fecha de recogida es obligatoria.")
            .Must(fecha => fecha >= DateTime.UtcNow.AddMinutes(30))
            .WithMessage("La recogida debe realizarse al menos 30 minutos en el futuro.");

        RuleFor(x => x.FechaDevolucion)
            .NotEmpty()
            .WithMessage("La fecha de devolución es obligatoria.")
            .Must((reserva, fecha) =>
                fecha >= reserva.FechaRecogida.AddHours(24))
            .WithMessage("La fecha de devolución debe ser al menos 24 horas posterior a la fecha de recogida.")
            .Must((reserva, fecha) =>
                fecha <= reserva.FechaRecogida.AddDays(30))
            .WithMessage("La fecha de devolución no puede superar los 30 días desde la recogida.");

        RuleFor(x => x.Lineas)
            .NotNull()
            .NotEmpty()
            .WithMessage("La reserva debe contener al menos una línea.");
    }
}
public class CreateReservaByCategoryRequestDtoValidator
    : AbstractValidator<ReservaCreateByCategoryRequestDto>
{
    public CreateReservaByCategoryRequestDtoValidator()
    {
        RuleFor(x => x.ClienteId)
            .GreaterThan(0)
            .WithMessage("El cliente es obligatorio.");

        RuleFor(x => x.Categoria)
            .IsInEnum()
            .WithMessage("La categoría del vehículo no es válida.");

        RuleFor(x => x.FechaRecogida)
            .NotEmpty()
            .WithMessage("La fecha de recogida es obligatoria.")
            .Must(fecha => fecha >= DateTime.UtcNow.AddMinutes(30))
            .WithMessage("La recogida debe realizarse al menos 30 minutos en el futuro.");

        RuleFor(x => x.FechaDevolucion)
            .NotEmpty()
            .WithMessage("La fecha de devolución es obligatoria.")
            .Must((reserva, fecha) =>
                fecha >= reserva.FechaRecogida.AddHours(24))
            .WithMessage("La fecha de devolución debe ser al menos 24 horas posterior a la fecha de recogida.")
            .Must((reserva, fecha) =>
                fecha <= reserva.FechaRecogida.AddDays(30))
            .WithMessage("La fecha de devolución no puede superar los 30 días desde la recogida.");

        RuleFor(x => x.Lineas)
            .NotNull()
            .NotEmpty()
            .WithMessage("La reserva debe contener al menos una línea.");
    }
}
public class ReservaUpdateFechaRequestDtoValidator
    : AbstractValidator<ReservaUpdateFechaRequestDto>
{
    public ReservaUpdateFechaRequestDtoValidator()
    {
        RuleFor(x => x.FechaRecogida)
            .NotEmpty()
            .WithMessage("La fecha de recogida es obligatoria.")
            .Must(fecha => fecha >= DateTime.UtcNow.AddMinutes(30))
            .WithMessage("La recogida debe realizarse al menos 30 minutos en el futuro.");

        RuleFor(x => x.FechaDevolucion)
            .NotEmpty()
            .WithMessage("La fecha de devolución es obligatoria.")
            .Must((reserva, fecha) =>
                fecha >= reserva.FechaRecogida.AddHours(24))
            .WithMessage("La fecha de devolución debe ser al menos 24 horas posterior a la fecha de recogida.");

        RuleFor(x => x.RowVersion)
            .NotEmpty()
            .WithMessage("La versión del registro es obligatoria.");
    }
}