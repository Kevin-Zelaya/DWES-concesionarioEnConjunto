using System;
using NUnit.Framework;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Pagos;
using APIAlquilerVehiculos.Mappers;
using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Models.Enums;

[TestFixture]
public class ReservasMappersTests
{
    [Test]
    public void ToEntity_ReservaCreateRequestDto_DebeMapearCorrectamente()
    {
        // Arrange
        var fechaRecogida = new DateTime(2026, 12, 10, 10, 0, 0);
        var fechaDevolucion = new DateTime(2026, 12, 15, 10, 0, 0);

        var dto = new ReservaCreateRequestDto(
            Lineas: new(),
            ClienteId: 20,
            Categoria: CategoriaEnum.Coupe,
            VehiculoId: "VEH-001",
            FechaRecogida: fechaRecogida,
            FechaDevolucion: fechaDevolucion
        );

        long trabajadorId = 30;

        // Act
        var resultado = dto.ToEntity(trabajadorId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.ClienteId, Is.EqualTo(dto.ClienteId));
            Assert.That(resultado.TrabajadorId, Is.EqualTo(trabajadorId));
            Assert.That(resultado.Categoria, Is.EqualTo(dto.Categoria));
            Assert.That(resultado.VehiculoId, Is.EqualTo(dto.VehiculoId));
            Assert.That(resultado.Estado, Is.EqualTo(Estado.Pendiente));
            Assert.That(resultado.Lineas, Is.Empty);
            Assert.That(resultado.PrecioTotal, Is.Zero);
            Assert.That(resultado.FechaCreacion, Is.Not.EqualTo(default(DateTime)));
        });
    }

    [Test]
    public void ToEntity_ReservaCreateRequestDto_SinTrabajador_DebeDejarloNulo()
    {
        // Arrange
        var dto = new ReservaCreateRequestDto(
            ClienteId: 20,
            Categoria: CategoriaEnum.Coupe,
            VehiculoId: "VEH-001",
            FechaRecogida: new DateTime(2026, 12, 10),
            FechaDevolucion: new DateTime(2026, 12, 15),
            Lineas: new()
        );

        // Act
        var resultado = dto.ToEntity(null);

        // Assert
        Assert.That(resultado.TrabajadorId, Is.Null);
    }

    [Test]
    public void ToEntity_LineaReservaCreateRequestDto_DebeMapearCorrectamente()
    {
        // Arrange
        var dto = new LineaReservaCreateRequestDto(
            TipoId: 1,
            Tipo: TipoLinea.Extra,
            Cantidad: 2
        );

        // Act
        var resultado = dto.ToEntity();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Tipo, Is.EqualTo(dto.Tipo));
            Assert.That(resultado.Cantidad, Is.EqualTo(dto.Cantidad));
            Assert.That(resultado.Concepto, Is.Empty);
            Assert.That(resultado.PrecioUnitario, Is.Zero);
            Assert.That(resultado.TipoPrecio, Is.EqualTo(default(TipoPrecio)));
            Assert.That(resultado.Subtotal, Is.Zero);
        });
    }

    [Test]
    public void ToDto_LineaReserva_DebeMapearCorrectamente()
    {
        // Arrange
        var linea = new LineaReserva
        {
            Id = 1,
            Tipo = TipoLinea.Vehiculo,
            Concepto = "Alquiler de vehículo",
            Cantidad = 5,
            PrecioUnitario = 50m,
            TipoPrecio = TipoPrecio.Diario,
            Subtotal = 250m
        };

        // Act
        var resultado = linea.ToDto();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Id, Is.EqualTo(linea.Id));
            Assert.That(resultado.Tipo, Is.EqualTo(linea.Tipo));
            Assert.That(resultado.Concepto, Is.EqualTo(linea.Concepto));
            Assert.That(resultado.Cantidad, Is.EqualTo(linea.Cantidad));
            Assert.That(resultado.PrecioUnitario, Is.EqualTo(linea.PrecioUnitario));
            Assert.That(resultado.TipoPrecio, Is.EqualTo(linea.TipoPrecio));
            Assert.That(resultado.Subtotal, Is.EqualTo(linea.Subtotal));
        });
    }

    [Test]
    public void ToResponse_Pago_DebeMapearCorrectamente()
    {
        // Arrange
        var pago = new Pago
        {
            Id = 1,
            ReservaId = 10,
            Importe = 250m,
            Divisa = "EUR",
            Estado = EstadoPago.Completado,
            MarcaTarjeta = MarcaTarjeta.Visa,
            Fecha = new DateTime(2026, 12, 7),
            UltimosCuatroDigitos = "1234",
            TipoOperacion = TipoOperacionPago.PagoInicial
        };

        // Act
        var resultado = pago.ToResponse();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Id, Is.EqualTo(pago.Id));
            Assert.That(resultado.ReservaId, Is.EqualTo(pago.ReservaId));
            Assert.That(resultado.Importe, Is.EqualTo(pago.Importe));
            Assert.That(resultado.Divisa, Is.EqualTo(pago.Divisa));
            Assert.That(resultado.Estado, Is.EqualTo(pago.Estado));
            Assert.That(resultado.MarcaTarjeta, Is.EqualTo(pago.MarcaTarjeta));
            Assert.That(resultado.Fecha, Is.EqualTo(pago.Fecha));
            Assert.That(resultado.UltimosCuatroDigitos, Is.EqualTo(pago.UltimosCuatroDigitos));
            Assert.That(resultado.TipoOperacion, Is.EqualTo(pago.TipoOperacion));
        });
    }

    [Test]
    public void ToDto_Reserva_DebeMapearReservaYAsociados()
    {
        // Arrange
        var fechaRecogida = new DateTime(2026, 12, 10);
        var fechaDevolucion = new DateTime(2026, 12, 15);

        var reserva = new Reserva
        {
            Id = 10,
            CodigoRefencia = "RES-TEST-10",
            ClienteId = 20,
            TrabajadorId = 30,
            Categoria = CategoriaEnum.Coupe,
            VehiculoId = "VEH-001",
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = fechaRecogida,
            FechaDevolucion = fechaDevolucion,
            Estado = Estado.Confirmada,
            PrecioTotal = 280m,
            Notas = "Reserva de prueba",
            RowVersion = 1,
            Lineas =
            [
                new LineaReserva
                {
                    Id = 1,
                    Tipo = TipoLinea.Vehiculo,
                    Concepto = "Alquiler de vehículo",
                    Cantidad = 5,
                    PrecioUnitario = 50m,
                    TipoPrecio = TipoPrecio.Diario,
                    Subtotal = 250m
                }
            ],
            Pagos =
            [
                new Pago
                {
                    Id = 1,
                    ReservaId = 10,
                    Importe = 280m,
                    Divisa = "EUR",
                    Estado = EstadoPago.Completado,
                    MarcaTarjeta = MarcaTarjeta.Mastercard,
                    Fecha = DateTime.UtcNow,
                    UltimosCuatroDigitos = "1234",
                    TipoOperacion = TipoOperacionPago.PagoInicial
                }
            ]
        };

        // Act
        var resultado = reserva.ToDto();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Id, Is.EqualTo(reserva.Id));
            Assert.That(resultado.CodigoRefencia, Is.EqualTo(reserva.CodigoRefencia));
            Assert.That(resultado.ClienteId, Is.EqualTo(reserva.ClienteId));
            Assert.That(resultado.TrabajadorId, Is.EqualTo(reserva.TrabajadorId));
            Assert.That(resultado.Categoria, Is.EqualTo(reserva.Categoria));
            Assert.That(resultado.VehiculoId, Is.EqualTo(reserva.VehiculoId));
            Assert.That(resultado.Estado, Is.EqualTo(reserva.Estado));
            Assert.That(resultado.DiasAlquiler, Is.EqualTo(5));
            Assert.That(resultado.PrecioTotal, Is.EqualTo(reserva.PrecioTotal));
            Assert.That(resultado.Notas, Is.EqualTo(reserva.Notas));
            Assert.That(resultado.RowVersion, Is.EqualTo(reserva.RowVersion));

            Assert.That(resultado.Lineas, Has.Count.EqualTo(1));
            Assert.That(resultado.Pagos, Has.Count.EqualTo(1));

            Assert.That(resultado.Lineas[0].Concepto, Is.EqualTo("Alquiler de vehículo"));
            Assert.That(resultado.Pagos[0].Importe, Is.EqualTo(280m));
        });
    }

    [Test]
    public void ToDto_ReservaSinLineasNiPagos_DebeDevolverColeccionesVacias()
    {
        // Arrange
        var reserva = new Reserva
        {
            Id = 10,
            CodigoRefencia = "RES-TEST-10",
            ClienteId = 20,
            Categoria = CategoriaEnum.Coupe,
            VehiculoId = "VEH-001",
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(2026, 12, 10),
            FechaDevolucion = new DateTime(2026, 12, 15),
            Estado = Estado.Pendiente,
            Lineas = [],
            Pagos = []
        };

        // Act
        var resultado = reserva.ToDto();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Lineas, Is.Empty);
            Assert.That(resultado.Pagos, Is.Empty);
        });
    }
}