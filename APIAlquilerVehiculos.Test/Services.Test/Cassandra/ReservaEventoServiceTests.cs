
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Configuration.Initializers;
using APIAlquilerVehiculos.Entities.Cassandra;
using APIAlquilerVehiculos.Services.Cassandra;
using Cassandra;
using NUnit.Framework;
using Testcontainers.Cassandra;

namespace APIAlquilerVehiculos.Test.Services.Cassandra;

[TestFixture]
public class ReservaEventoServiceTests
{
    private CassandraContainer _container = null!;
    private global::Cassandra.Cluster _cluster = null!;
    private global::Cassandra.ISession _adminSession = null!;
    private global::Cassandra.ISession _session = null!;
    private ReservaEventoService _service = null!;

    private string _keyspace = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // Arrange: iniciar Cassandra en Docker.
        _container = new CassandraBuilder("cassandra:5.0.9")
            .Build();

        await _container.StartAsync();

        // Conectar con el contenedor.
        _cluster = global::Cassandra.Cluster.Builder()
            .AddContactPoint(_container.Hostname)
            .WithPort(_container.GetMappedPublicPort(9042))
            .Build();

        _adminSession = _cluster.Connect();

        // Crear un keyspace exclusivo para estos tests.
        _keyspace = $"test_eventos_{Guid.NewGuid():N}";

        _adminSession.Execute($@"
            CREATE KEYSPACE {_keyspace}
            WITH replication = {{
                'class': 'SimpleStrategy',
                'replication_factor': 1
            }}
        ");

        _session = _cluster.Connect(_keyspace);

        // Crear las tablas mediante el inicializador de la API.
        var initializer = new CassandraInitializer(_session);
        initializer.Initialize();

        _service = new ReservaEventoService(_session);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _session?.Dispose();
        _adminSession?.Dispose();
        _cluster?.Dispose();

        if (_container is not null)
            await _container.DisposeAsync();
    }

    // =========================
    // Helpers
    // =========================

    private static ReservaEvento CrearEventoValido()
    {
        return new ReservaEvento
        {
            EventoId = Guid.NewGuid(),
            ReservaId = Random.Shared.NextInt64(1, long.MaxValue),
            CodigoReferencia = "RES-TEST-001",
            TipoEvento = "ReservaCreada",
            FechaEvento = DateTime.UtcNow,
            VehiculoId = "VEH-TEST-001",
            Modelo = "Toyota Corolla",
            Categoria = "Compacto",
            Polizas = ["Seguro básico", "Seguro premium"],
            FechaRecogida = DateTime.UtcNow.AddDays(2),
            FechaDevolucion = DateTime.UtcNow.AddDays(5)
        };
    }

    // =========================
    // RegistrarEventoAsync
    // =========================

    [Test]
    public async Task RegistrarEventoAsync_GuardaEventoEnHistorialReserva()
    {
        // Arrange
        var evento = CrearEventoValido();

        // Act
        await _service.RegistrarEventoAsync(evento);

        // Assert
        var resultado = await _session.ExecuteAsync(
            _session.Prepare(@"
                SELECT *
                FROM reserva_eventos
                WHERE reserva_id = ?
            ").Bind(evento.ReservaId));

        var fila = resultado.SingleOrDefault();

        Assert.That(fila, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(fila!.GetValue<Guid>("evento_id"),
                Is.EqualTo(evento.EventoId));

            Assert.That(fila.GetValue<string>("codigo_referencia"),
                Is.EqualTo(evento.CodigoReferencia));

            Assert.That(fila.GetValue<string>("tipo_evento"),
                Is.EqualTo(evento.TipoEvento));

            Assert.That(fila.GetValue<string>("vehiculo_id"),
                Is.EqualTo(evento.VehiculoId));

            Assert.That(fila.GetValue<string>("modelo"),
                Is.EqualTo(evento.Modelo));

            Assert.That(fila.GetValue<string>("categoria"),
                Is.EqualTo(evento.Categoria));

            Assert.That(fila.GetValue<IList<string>>("polizas"),
                Is.EquivalentTo(evento.Polizas));
        });
    }

    [Test]
    public async Task RegistrarEventoAsync_GuardaEventoEnTablaEventosPorDia()
    {
        // Arrange
        var evento = CrearEventoValido();

        var fechaDia = new LocalDate(
            evento.FechaEvento.Year,
            evento.FechaEvento.Month,
            evento.FechaEvento.Day);

        // Act
        await _service.RegistrarEventoAsync(evento);

        // Assert
        var resultado = await _session.ExecuteAsync(
            _session.Prepare(@"
                SELECT *
                FROM eventos_por_dia
                WHERE fecha_dia = ?
            ").Bind(fechaDia));

        var fila = resultado.SingleOrDefault(
            r => r.GetValue<Guid>("evento_id") == evento.EventoId);

        Assert.That(fila, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(fila!.GetValue<long>("reserva_id"),
                Is.EqualTo(evento.ReservaId));

            Assert.That(fila.GetValue<string>("codigo_referencia"),
                Is.EqualTo(evento.CodigoReferencia));

            Assert.That(fila.GetValue<string>("tipo_evento"),
                Is.EqualTo(evento.TipoEvento));

            Assert.That(fila.GetValue<string>("modelo"),
                Is.EqualTo(evento.Modelo));

            Assert.That(fila.GetValue<string>("categoria"),
                Is.EqualTo(evento.Categoria));

            Assert.That(fila.GetValue<IList<string>>("polizas"),
                Is.EquivalentTo(evento.Polizas));
        });
    }

    [Test]
    public async Task RegistrarEventoAsync_VariosEventosMismaReserva_ConservaTodos()
    {
        // Arrange
        var reservaId = Random.Shared.NextInt64(1, long.MaxValue);

        var eventoCreado = CrearEventoValido();
        eventoCreado.ReservaId = reservaId;
        eventoCreado.TipoEvento = "ReservaCreada";

        var eventoRecogido = CrearEventoValido();
        eventoRecogido.ReservaId = reservaId;
        eventoRecogido.TipoEvento = "VehiculoRecogido";

        // Act
        await _service.RegistrarEventoAsync(eventoCreado);
        await _service.RegistrarEventoAsync(eventoRecogido);

        // Assert
        var resultado = await _session.ExecuteAsync(
            _session.Prepare(@"
                SELECT evento_id, tipo_evento
                FROM reserva_eventos
                WHERE reserva_id = ?
            ").Bind(reservaId));

        var eventos = resultado.ToList();

        Assert.That(eventos, Has.Count.EqualTo(2));

        Assert.That(
            eventos.Select(e => e.GetValue<Guid>("evento_id")),
            Is.EquivalentTo(new[]
            {
                eventoCreado.EventoId,
                eventoRecogido.EventoId
            }));

        Assert.That(
            eventos.Select(e => e.GetValue<string>("tipo_evento")),
            Is.EquivalentTo(new[]
            {
                "ReservaCreada",
                "VehiculoRecogido"
            }));
    }
}
