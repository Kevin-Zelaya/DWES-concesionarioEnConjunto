using System;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Validators.Vehiculo;
using FluentValidation.TestHelper;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Validators.Test.Vehiculos;

[TestFixture]
public class VehiculoValidatorTests
{
    private VehiculoValidator _createValidator = null!;
    private VehiculoValidatorUpdate _updateValidator = null!;

    [SetUp]
    public void SetUp()
    {
        _createValidator = new VehiculoValidator();
        _updateValidator = new VehiculoValidatorUpdate();
    }

    [Test]
    public void CreateValidator_ConDatosValidos_NoDevuelveErrores()
    {
        var result = _createValidator.TestValidate(CrearCreateDto());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [TestCase("123ABC")]
    [TestCase("1234AAA")]
    public void CreateValidator_ConMatriculaInvalida_DevuelveError(string matricula)
    {
        var dto = CrearCreateDto();
        dto.Matricula = matricula;

        _createValidator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x.Matricula);
    }

    [TestCase("CBMR", CategoriaEnum.Sedan)]
    [TestCase("CLMR", CategoriaEnum.Hatchback)]
    public void CreateValidator_CuandoCategoriaNoCorrespondeAlAcriss_DevuelveError(
        string acriss, CategoriaEnum categoria)
    {
        var dto = CrearCreateDto();
        dto.Acriss = acriss;
        dto.Categoria = categoria;

        _createValidator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x);
    }

    [Test]
    public void CreateValidator_ConAcrissInvalido_DevuelveError()
    {
        var dto = CrearCreateDto();
        dto.Acriss = "INVALID";

        _createValidator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x.Acriss);
    }

    [Test]
    public void CreateValidator_ConCaracteristicasFueraDeRango_DevuelveErrores()
    {
        var dto = CrearCreateDto();
        dto.Autonomia = 0;
        dto.Maletero = 0;
        dto.NumeroPlazas = 0;
        dto.PrecioPorDia = 0;

        var result = _createValidator.TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Autonomia);
        result.ShouldHaveValidationErrorFor(x => x.Maletero);
        result.ShouldHaveValidationErrorFor(x => x.NumeroPlazas);
        result.ShouldHaveValidationErrorFor(x => x.PrecioPorDia);
    }

    [Test]
    public void UpdateValidator_ConDatosValidos_NoDevuelveErrores()
    {
        var result = _updateValidator.TestValidate(CrearUpdateDto());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [TestCase("123ABC")]
    [TestCase("1234AAA")]
    public void UpdateValidator_ConMatriculaInvalida_DevuelveError(string matricula)
    {
        var dto = CrearUpdateDto();
        dto.Matricula = matricula;

        _updateValidator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x.Matricula);
    }

    [Test]
    public void UpdateValidator_ConCategoriaIncompatibleConAcriss_DevuelveError()
    {
        var dto = CrearUpdateDto();
        dto.Acriss = "CBMR";
        dto.Categoria = CategoriaEnum.Sedan;

        _updateValidator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x);
    }

    [Test]
    public void UpdateValidator_ConValoresFueraDeRango_DevuelveErrores()
    {
        var dto = CrearUpdateDto();
        dto.Autonomia = 0;
        dto.Maletero = 0;
        dto.NumeroPlazas = 0;
        dto.PrecioPorDia = 0;

        var result = _updateValidator.TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Autonomia);
        result.ShouldHaveValidationErrorFor(x => x.Maletero);
        result.ShouldHaveValidationErrorFor(x => x.NumeroPlazas);
        result.ShouldHaveValidationErrorFor(x => x.PrecioPorDia);
    }

    private static VehiculoCreateDto CrearCreateDto() => new()
    {
        Matricula = "1234BCD",
        MarcaId = 1,
        Modelo = "Corolla",
        Acriss = "CBMR",
        Categoria = CategoriaEnum.Hatchback,
        ConcesionarioId = 1,
        Color = "Azul",
        Combustible = CombustibleEnum.Diesel,
        Maletero = 420,
        NumeroPlazas = 5,
        Autonomia = 650,
        Estado = EstadoEnum.Disponible,
        PrecioPorDia = 75.50,
        UltimaRevision = DateTime.UtcNow,
        Activo = true
    };

    private static VehiculoUpdateDto CrearUpdateDto() => new()
    {
        Matricula = "1234BCD",
        MarcaId = 1,
        Modelo = "Corolla",
        Acriss = "CBMR",
        Categoria = CategoriaEnum.Hatchback,
        ConcesionarioId = 1,
        Color = "Azul",
        Combustible = CombustibleEnum.Diesel,
        Maletero = 420,
        NumeroPlazas = 5,
        Autonomia = 650,
        Imagenes = 3,
        Estado = EstadoEnum.Disponible,
        PrecioPorDia = 75.50m,
        UltimaRevision = DateTime.UtcNow,
        Activo = true
    };
}
