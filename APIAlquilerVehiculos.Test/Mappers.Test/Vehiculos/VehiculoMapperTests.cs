using System;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Mappers.Vehiculos;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using FluentAssertions;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Mappers.Test.Vehiculos;

[TestFixture]
public class VehiculoMapperTests
{
    private static Vehiculo CrearVehiculo() => new()
    {
        Id = "ABCDEFGHIJK",
        Matricula = "1234BCD",
        MarcaId = 12,
        Modelo = "Corolla",
        Acriss = "CBMR",
        categoria = CategoriaEnum.Hatchback,
        Concesionario_id = 7,
        Color = "Azul",
        Combustible = CombustibleEnum.Diesel,
        Maletero = 420,
        NumeroPlazas = 5,
        Autonomia = 650,
        AlbumId = 3,
        Album = new Album { Id = 3, Imagenes = [new Imagen { FileName = "/uploads/imagenes/foto.jpg" }] },
        Estado = EstadoEnum.Disponible,
        precioPorDia = 75.50m,
        UltimaRevision = new DateTime(2026, 5, 10, 9, 30, 0, DateTimeKind.Utc),
        Activo = true,
        Marca = new Marca { Id = 12, Nombre = "Toyota" },
        CreatedAt = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc),
        UpdatedAt = new DateTime(2026, 2, 1, 11, 0, 0, DateTimeKind.Utc)
    };

    [Test]
    public void ToCatalogoResponseDto_CopiaDatosDelVehiculoYValoresCalculados()
    {
        var vehiculo = CrearVehiculo();

        var dto = vehiculo.ToCatalogoResponseDto(151m, 4.7m);

        dto.Matricula.Should().Be(vehiculo.Matricula);
        dto.valoracion.Should().Be(4.7m);
        dto.MarcaId.Should().Be(vehiculo.MarcaId);
        dto.Marca.Should().Be("Toyota");
        dto.Modelo.Should().Be(vehiculo.Modelo);
        dto.Acriss.Should().Be(vehiculo.Acriss);
        dto.Categoria.Should().Be(vehiculo.categoria);
        dto.ConcesionarioId.Should().Be(vehiculo.Concesionario_id);
        dto.Color.Should().Be(vehiculo.Color);
        dto.Combustible.Should().Be(vehiculo.Combustible);
        dto.Maletero.Should().Be(vehiculo.Maletero);
        dto.NumeroPlazas.Should().Be(vehiculo.NumeroPlazas);
        dto.Autonomia.Should().Be(vehiculo.Autonomia);
        dto.Imagenes.Should().Be(vehiculo.AlbumId);
        dto.Estado.Should().Be(vehiculo.Estado);
        dto.PrecioDeAlquilerSegunfechas.Should().Be(151m);
        dto.Fotos.Should().ContainSingle(f => f.FileName == "/uploads/imagenes/foto.jpg");
    }

    [Test]
    public void ToResponseDto_CopiaTodosLosCamposDeRespuesta()
    {
        var vehiculo = CrearVehiculo();

        var dto = vehiculo.ToResponseDto();

        dto.Id.Should().Be(vehiculo.Id);
        dto.Matricula.Should().Be(vehiculo.Matricula);
        dto.MarcaId.Should().Be(vehiculo.MarcaId);
        dto.Marca.Should().Be("Toyota");
        dto.Modelo.Should().Be(vehiculo.Modelo);
        dto.Acriss.Should().Be(vehiculo.Acriss);
        dto.Categoria.Should().Be(vehiculo.categoria);
        dto.ConcesionarioId.Should().Be(vehiculo.Concesionario_id);
        dto.Color.Should().Be(vehiculo.Color);
        dto.Combustible.Should().Be(vehiculo.Combustible);
        dto.Maletero.Should().Be(vehiculo.Maletero);
        dto.NumeroPlazas.Should().Be(vehiculo.NumeroPlazas);
        dto.Autonomia.Should().Be(vehiculo.Autonomia);
        dto.Imagenes.Should().Be(vehiculo.AlbumId);
        dto.Estado.Should().Be(vehiculo.Estado);
        dto.PrecioPorDia.Should().Be(vehiculo.precioPorDia);
        dto.UltimaRevision.Should().Be(vehiculo.UltimaRevision);
        dto.Activo.Should().Be(vehiculo.Activo);
        dto.CreatedAt.Should().Be(vehiculo.CreatedAt);
        dto.UpdatedAt.Should().Be(vehiculo.UpdatedAt);
        dto.Fotos.Should().ContainSingle(f => f.FileName == "/uploads/imagenes/foto.jpg");
    }

    [Test]
    public void ToResponseDto_SinMarcaCargada_DevuelveNombreVacio()
    {
        var vehiculo = CrearVehiculo();
        vehiculo.Marca = null!;

        vehiculo.ToResponseDto().Marca.Should().BeEmpty();
    }

    [Test]
    public void ToVehiculo_DesdeCreateDto_CopiaLosCamposDeCreacion()
    {
        var dto = CrearCreateDto();

        var vehiculo = dto.ToVehiculo();

        vehiculo.Matricula.Should().Be(dto.Matricula);
        vehiculo.MarcaId.Should().Be(dto.MarcaId);
        vehiculo.Modelo.Should().Be(dto.Modelo);
        vehiculo.Acriss.Should().Be(dto.Acriss);
        vehiculo.categoria.Should().Be(dto.Categoria);
        vehiculo.Concesionario_id.Should().Be(dto.ConcesionarioId);
        vehiculo.Color.Should().Be(dto.Color);
        vehiculo.Combustible.Should().Be(dto.Combustible);
        vehiculo.Maletero.Should().Be(dto.Maletero);
        vehiculo.NumeroPlazas.Should().Be(dto.NumeroPlazas);
        vehiculo.Autonomia.Should().Be(dto.Autonomia);
        vehiculo.Estado.Should().Be(dto.Estado);
        vehiculo.precioPorDia.Should().Be((decimal)dto.PrecioPorDia);
        vehiculo.UltimaRevision.Should().Be(dto.UltimaRevision);
        vehiculo.Activo.Should().BeTrue();
    }

    [Test]
    public void ToVehiculo_DesdeUpdateDto_CopiaLosCamposDeActualizacion()
    {
        var dto = CrearUpdateDto();

        var vehiculo = dto.ToVehiculo();

        vehiculo.Matricula.Should().Be(dto.Matricula);
        vehiculo.MarcaId.Should().Be(dto.MarcaId);
        vehiculo.Modelo.Should().Be(dto.Modelo);
        vehiculo.Acriss.Should().Be(dto.Acriss);
        vehiculo.categoria.Should().Be(dto.Categoria);
        vehiculo.Concesionario_id.Should().Be(dto.ConcesionarioId);
        vehiculo.Color.Should().Be(dto.Color);
        vehiculo.Combustible.Should().Be(dto.Combustible);
        vehiculo.Maletero.Should().Be(dto.Maletero);
        vehiculo.NumeroPlazas.Should().Be(dto.NumeroPlazas);
        vehiculo.Autonomia.Should().Be(dto.Autonomia);
        vehiculo.AlbumId.Should().Be(dto.Imagenes);
        vehiculo.Estado.Should().Be(dto.Estado);
        vehiculo.precioPorDia.Should().Be(dto.PrecioPorDia);
        vehiculo.UltimaRevision.Should().Be(dto.UltimaRevision);
        vehiculo.Activo.Should().BeTrue();
    }

    private static VehiculoCreateDto CrearCreateDto() => new()
    {
        Matricula = "1234BCD",
        MarcaId = 12,
        Modelo = "Corolla",
        Acriss = "CBMR",
        Categoria = CategoriaEnum.Hatchback,
        ConcesionarioId = 7,
        Color = "Azul",
        Combustible = CombustibleEnum.Diesel,
        Maletero = 420,
        NumeroPlazas = 5,
        Autonomia = 650,
        Estado = EstadoEnum.Disponible,
        PrecioPorDia = 75.50,
        UltimaRevision = new DateTime(2026, 5, 10, 9, 30, 0, DateTimeKind.Utc),
        Activo = true
    };

    private static VehiculoUpdateDto CrearUpdateDto() => new()
    {
        Matricula = "1234BCD",
        MarcaId = 12,
        Modelo = "Corolla",
        Acriss = "CBMR",
        Categoria = CategoriaEnum.Hatchback,
        ConcesionarioId = 7,
        Color = "Azul",
        Combustible = CombustibleEnum.Diesel,
        Maletero = 420,
        NumeroPlazas = 5,
        Autonomia = 650,
        Imagenes = 3,
        Estado = EstadoEnum.Disponible,
        PrecioPorDia = 75.50m,
        UltimaRevision = new DateTime(2026, 5, 10, 9, 30, 0, DateTimeKind.Utc),
        Activo = true
    };
}
