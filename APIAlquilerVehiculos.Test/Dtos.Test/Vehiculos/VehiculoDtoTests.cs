using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Dtos.Test.Vehiculos;

[TestFixture]
public class VehiculoDtoTests
{
    [Test]
    public void VehiculoCreateDto_ConDatosValidos_CumpleDataAnnotations()
    {
        var dto = CrearCreateDto();

        var resultados = Validar(dto);

        Assert.That(resultados, Is.Empty);
    }

    [Test]
    public void VehiculoCreateDto_ConRangosInvalidos_DevuelveErrores()
    {
        var dto = CrearCreateDto();
        dto.Maletero = -1;
        dto.NumeroPlazas = 21;
        dto.Autonomia = -1;
        dto.PrecioPorDia = -1;

        var resultados = Validar(dto);

        Assert.That(resultados.Select(x => x.MemberNames.Single()),
            Is.EquivalentTo(new[]
            {
                nameof(VehiculoCreateDto.Maletero),
                nameof(VehiculoCreateDto.NumeroPlazas),
                nameof(VehiculoCreateDto.Autonomia),
                nameof(VehiculoCreateDto.PrecioPorDia)
            }));
    }

    [Test]
    public void VehiculoUpdateDto_SinCambios_CumpleDataAnnotations()
    {
        var resultados = Validar(new VehiculoUpdateDto());

        Assert.That(resultados, Is.Empty);
    }

    [Test]
    public void VehiculoUpdateDto_ConValoresFueraDeRango_DevuelveErrores()
    {
        var dto = new VehiculoUpdateDto
        {
            Maletero = -1,
            NumeroPlazas = 0,
            Autonomia = -1,
            PrecioPorDia = -1
        };

        var resultados = Validar(dto);

        Assert.That(resultados.Select(x => x.MemberNames.Single()),
            Is.EquivalentTo(new[]
            {
                nameof(VehiculoUpdateDto.Maletero),
                nameof(VehiculoUpdateDto.NumeroPlazas),
                nameof(VehiculoUpdateDto.Autonomia),
                nameof(VehiculoUpdateDto.PrecioPorDia)
            }));
    }

    [Test]
    public void AppDbContext_ModeloVehiculo_ConfiguraClaveIndiceYConversiones()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=metadata_only;Username=test;Password=test")
            .Options;

        using var context = new AppDbContext(options);
        var entity = context.Model.FindEntityType(typeof(Vehiculo));

        Assert.That(entity, Is.Not.Null);
        Assert.That(entity!.FindPrimaryKey()!.Properties.Select(x => x.Name),
            Is.EqualTo(new[] { nameof(Vehiculo.Id) }));
        Assert.That(entity.GetIndexes().Any(index =>
            index.IsUnique &&
            index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(Vehiculo.Matricula) })), Is.True);
        Assert.That(entity.FindProperty(nameof(Vehiculo.categoria))!
            .GetTypeMapping().Converter!.ProviderClrType, Is.EqualTo(typeof(string)));
        Assert.That(entity.FindProperty(nameof(Vehiculo.Combustible))!
            .GetTypeMapping().Converter!.ProviderClrType, Is.EqualTo(typeof(string)));
        Assert.That(entity.FindProperty(nameof(Vehiculo.Estado))!
            .GetTypeMapping().Converter!.ProviderClrType, Is.EqualTo(typeof(string)));
        Assert.That(entity.FindProperty(nameof(Vehiculo.Id))!.GetMaxLength(), Is.EqualTo(11));
    }

    private static List<ValidationResult> Validar(object dto)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            resultados,
            validateAllProperties: true);
        return resultados;
    }

    private static VehiculoCreateDto CrearCreateDto() => new()
    {
        Matricula = "1234BCD",
        MarcaId = 1,
        Modelo = "Corolla",
        Acriss = "CBMR",
        Categoria = APIAlquilerVehiculos.Models.Enums.CategoriaEnum.Hatchback,
        ConcesionarioId = 1,
        Color = "Azul",
        Combustible = APIAlquilerVehiculos.Models.Enums.CombustibleEnum.Diesel,
        Maletero = 420,
        NumeroPlazas = 5,
        Autonomia = 650,
        Estado = APIAlquilerVehiculos.Models.Enums.EstadoEnum.Disponible,
        PrecioPorDia = 75.50,
        UltimaRevision = DateTime.UtcNow,
        Activo = true
    };
}
