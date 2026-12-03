using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Models.Enums;
using FluentValidation;

namespace APIAlquilerVehiculos.Validators.Vehiculo;

public class VehiculoValidatorUpdate : AbstractValidator<VehiculoUpdateDto>
{
    public VehiculoValidatorUpdate()
    {
        RuleFor(x => x.Acriss)
            .Length(4)
            .Matches(@"^[MNEHCDIJSRFGPULWOX]{1}[BCDWVLSTFJXPQZEMRHYNGK]{1}[MNCABDQHF]{1}[VZDQHIECRNLSABMFUX]{1}$")
            .WithMessage("El codigo acriss debe tener un formato valido");
        
        RuleFor(x => x.Autonomia).GreaterThan(0)
            .WithMessage("El campo autonomia no debe ser menor que 0");

        RuleFor(x => x).Must(RelacionCategoriaAcris)
            .WithMessage("El codigo acris y la categoria deven estar correlacionados");

        RuleFor(x => x.Categoria);
        
        RuleFor(x => x.Color);
        
        
        RuleFor(x => x.ConcesionarioId);
        
        RuleFor(x => x.Maletero).GreaterThan(0)
            .WithMessage("El campo maletero no debe ser menor que 0");
        
        RuleFor(x => x.Matricula)
            .Matches(@"^[0-9]{4}[BCDFGHJKLMNPRSTVWXYZ]{3}$")
            .WithMessage("La matricula debe tener un formato valido");

        RuleFor(x => x.Modelo);
        
        RuleFor(x => x.PrecioPorDia).GreaterThan(0).WithMessage("El campo PrecioPorDia no debe ser menor que 0");

        RuleFor(x => x.NumeroPlazas).GreaterThan(0).WithMessage("El campo NumeroPlazas no debe ser menor que 0");

        RuleFor(x => x.Estado);
    }

    private static bool RelacionCategoriaAcris(VehiculoUpdateDto obj)
    {
        var acris = obj.Acriss.Substring(1,1).ToUpper();
        var categoria = obj.Categoria;

        bool correct = acris switch
        {
            "B" or "C" or "D" => categoria==CategoriaEnum.Hatchback,
            "W" => categoria==CategoriaEnum.Familiar,
            "V" or "K" or "H" => categoria==CategoriaEnum.Furgoneta,
            "L" => categoria==CategoriaEnum.Sedan,
            "T" or "N" => categoria==CategoriaEnum.Descapotable,
            "F" or "G" => categoria==CategoriaEnum.Suv,
            "J" => categoria==CategoriaEnum.Todoterreno,
            "E" => categoria==CategoriaEnum.Coupe,
            "S" => categoria==CategoriaEnum.Deportivo,
            "X" or "Z" or "R" => categoria==CategoriaEnum.Especial,
            "P" or "Q" => categoria==CategoriaEnum.PickUpp,
            _ => false
        };
        return correct;
    }
}