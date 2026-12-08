using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Enums;
using CSharpFunctionalExtensions;
using FluentValidation;

namespace APIAlquilerVehiculos.Validators.Vehiculo;

public class VehiculoValidator : AbstractValidator<VehiculoCreateDto>
{
    public VehiculoValidator()
    {
        RuleFor(x => x.Acriss)
            .NotEmpty()
            .WithMessage("El codigo acriss no puede seer nulo")
            .Length(4)
            .Matches(@"^[MNEHCDIJSRFGPULWOX]{1}[BCDWVLSTFJXPQZEMRHYNGK]{1}[MNCABDQHF]{1}[VZDQHIECRNLSABMFUX]{1}$")
            .WithMessage("El codigo acriss debe tener un formato valido");
        
        RuleFor(x => x.Autonomia)
            .NotEmpty()
            .WithMessage("El campo autonomia no debe ser nulo")
            .GreaterThan(0)
            .WithMessage("El campo autonomia no debe ser menor que 0");

        RuleFor(x => x).Must(RelacionCategoriaAcris)
            .WithMessage("El codigo acris y la categoria deven estar correlacionados");
        
        RuleFor(x => x.Categoria)
            .NotEmpty()
            .IsInEnum();
            // .Must(x => x is CategoriaEnum);
        
        RuleFor(x => x.Color).NotEmpty()
            .WithMessage("El campo color no debe ser nulo");
        
        RuleFor(x => x.Combustible).NotEmpty()
            .WithMessage("El campo combustible no debe ser nulo");
        
        RuleFor(x => x.ConcesionarioId).NotEmpty()
            .WithMessage("El campo concesionario no debe ser nulo");
        
        RuleFor(x => x.Maletero).NotEmpty()
            .WithMessage("El campo maletero no debe ser nulo")
            .GreaterThan(0)
            .WithMessage("El campo maletero no debe ser menor que 0");
        
        RuleFor(x => x.Matricula)
            .NotEmpty()
            .WithMessage("El campo matricula no deve ser nulo")
            .Matches(@"^[0-9]{4}[BCDFGHJKLMNPRSTVWXYZ]{3}$")
            .WithMessage("La matricula debe tener un formato valido");
        
        RuleFor(x => x.Modelo).NotEmpty()
            .WithMessage("El campo modelo no debe ser nulo");
        
        RuleFor(x => x.PrecioPorDia).NotEmpty()
            .WithMessage("El campo PrecioPorDia no debe ser nulo")
            .GreaterThan(0)
            .WithMessage("El campo PrecioPorDia no debe ser menor que 0");;
        
        RuleFor(x => x.NumeroPlazas).NotEmpty()
            .WithMessage("El campo numeroPlazas no debe ser nulo")
            .GreaterThan(0)
            .WithMessage("El campo NumeroPlazas no debe ser menor que 0");
    }

    private static bool RelacionCategoriaAcris(VehiculoCreateDto obj)
    {
        var acris = obj.Acriss.Substring(1,1).ToUpper();
        var categoria = obj.Categoria;

        bool correct = acris switch
        {
            "B" or "C" or "D" => (categoria == CategoriaEnum.Hatchback),
            "W" => (categoria == CategoriaEnum.Familiar),
            "V" or "K" or "H" => (categoria == CategoriaEnum.Furgoneta),
            "M" => (categoria == CategoriaEnum.Monovolumen),
            "L" => (categoria == CategoriaEnum.Sedan),
            "T" or "N" => (categoria == CategoriaEnum.Descapotable),
            "F" or "G" => (categoria == CategoriaEnum.Suv),
            "J" => (categoria == CategoriaEnum.Todoterreno),
            "E" => (categoria == CategoriaEnum.Coupe),
            "S" => (categoria == CategoriaEnum.Deportivo),
            "X" or "Z" or "R" => (categoria == CategoriaEnum.Especial),
            "P" or "Q" => (categoria == CategoriaEnum.PickUpp),
            _ => false
        };
        return correct;
    }
}