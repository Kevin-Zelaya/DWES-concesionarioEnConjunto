
using System;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Configuration.Initializers;
using Cassandra;
using NUnit.Framework;
using Testcontainers.Cassandra;

namespace APIAlquilerVehiculos.Test.Infrastructure.Cassandra;

[TestFixture]
public class CassandraIntegrationTests
{
    private CassandraContainer _container = null!;
    private ICluster _cluster = null!;
    private global::Cassandra.ISession _adminSession = null!;
    private global::Cassandra.ISession _session = null!;
    private string _keyspace = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        // Iniciamos un Cassandra real en Docker.
        _container = new CassandraBuilder("cassandra:5.0.9")
            .Build();

        await _container.StartAsync();

        // Creamos la conexión con Cassandra.
        _cluster = Cluster.Builder()
            .WithConnectionString(_container.GetConnectionString())
            .Build();

        _adminSession = _cluster.Connect();

        // Creamos un keyspace exclusivo para las pruebas.
        _keyspace = $"test_cassandra_{Guid.NewGuid():N}";

        _adminSession.Execute($@"
            CREATE KEYSPACE {_keyspace}
            WITH replication = {{
                'class': 'SimpleStrategy',
                'replication_factor': 1
            }}");

        // Nos conectamos al keyspace de pruebas.
        _session = _cluster.Connect(_keyspace);

        // Ejecutamos el inicializador real de la aplicación.
        var initializer = new CassandraInitializer(_session);
        initializer.Initialize();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        // Cerramos las sesiones y el clúster.
        _session?.Dispose();
        _adminSession?.Dispose();
        _cluster?.Dispose();

        // Eliminamos el contenedor de pruebas.
        if (_container != null)
        {
            await _container.DisposeAsync();
        }
    }

    // =========================
    // Conexion con Cassandra
    // =========================

    [Test]
    public void Conexion_CuandoCassandraEstaDisponible_DevuelveVersion()
    {
        
        var row = _session.Execute(
            "SELECT release_version FROM system.local"
        ).First();

        var version = row.GetValue<string>("release_version");

        Assert.That(version, Is.Not.Null.And.Not.Empty);
    }

    // =========================
    // Creacion de tablas
    // =========================

    [Test]
    public void Initialize_CuandoSeEjecuta_CreaTodasLasTablas()
    {
        var statement = _session.Prepare(@"
            SELECT table_name
            FROM system_schema.tables
            WHERE keyspace_name = ?
        ");

        var rows = _session.Execute(statement.Bind(_keyspace));

        var tablas = rows
            .Select(row => row.GetValue<string>("table_name"))
            .ToHashSet();

        var tablasEsperadas = new[]
        {
            "reserva_eventos",
            "eventos_por_dia",
            "estadisticas_modelos",
            "estadisticas_polizas",
            "estadisticas_categorias",
            "estadisticas_ocupacion"
        };

        Assert.That(tablas, Is.EquivalentTo(tablasEsperadas));
    }

    // =========================
    // Insercion y consulta
    // =========================

    [Test]
    public void EstadisticasModelos_CuandoSeInsertaUnRegistro_PuedeRecuperarse()
    {
        var mes = new LocalDate(2026, 12, 1);
        const string modelo = "Test Modelo Cassandra";
        const int totalReservas = 15;

        var insert = _session.Prepare(@"
            INSERT INTO estadisticas_modelos
                (mes, modelo, total_reservas)
            VALUES (?, ?, ?)
        ");

        _session.Execute(insert.Bind(mes, modelo, totalReservas));

        var select = _session.Prepare(@"
            SELECT mes, modelo, total_reservas
            FROM estadisticas_modelos
            WHERE mes = ? AND modelo = ?
        ");

        var resultado = _session.Execute(
            select.Bind(mes, modelo)
        ).FirstOrDefault();

        Assert.That(resultado, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                resultado!.GetValue<string>("modelo"),
                Is.EqualTo(modelo)
            );

            Assert.That(
                resultado.GetValue<int>("total_reservas"),
                Is.EqualTo(totalReservas)
            );
        });
    }
}
