using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Services.hubs;
using Microsoft.AspNetCore.SignalR;
using Moq;
using NUnit.Framework;
using StackExchange.Redis;

namespace APIAlquilerVehiculos.Test.Services.Test.Infraestructura;

/// <summary>
/// Tests de <see cref="NotificationService"/>: envía notificaciones a grupos de SignalR.
/// El IHubContext se simula; "SendAsync" es un método de extensión que por dentro llama a SendCoreAsync,
/// por eso es SendCoreAsync lo que configuramos y verificamos en el mock.
/// </summary>
[TestFixture]
public class NotificationServiceTests
{
    private Mock<IClientProxy> _proxyMock = null!;
    private Mock<IHubClients> _clientsMock = null!;
    private NotificationService _service = null!;

    private static readonly ResourceNotification<long> Notificacion = new()
    {
        Resource = "Reserva",
        Action = "Creada",
        ResourceId = 1
    };

    [SetUp]
    public void SetUp()
    {
        _proxyMock = new Mock<IClientProxy>();
        _clientsMock = new Mock<IHubClients>();
        _clientsMock.Setup(c => c.Group(It.IsAny<string>())).Returns(_proxyMock.Object);

        var hubMock = new Mock<IHubContext<CocheHubs>>();
        hubMock.SetupGet(h => h.Clients).Returns(_clientsMock.Object);

        _service = new NotificationService(hubMock.Object);
    }

    [Test]
    public async Task NotificarAdminsAsync_EnviaAlGrupoDeAdmins()
    {
        // Act
        await _service.NotifyAdminsAsync(Notificacion);

        // Assert
        _clientsMock.Verify(c => c.Group("admins"), Times.Once);
        _proxyMock.Verify(p => p.SendCoreAsync(
                "ResourceUpdated",
                It.Is<object?[]>(args => args.Length == 1 && args[0] == Notificacion),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task NotificarUsuarioAsync_EnviaAlGrupoDelUsuario()
    {
        // Act
        await _service.NotifyUserAsync("42", Notificacion);

        // Assert: el grupo personal de cada usuario es "user-{id}"
        _clientsMock.Verify(c => c.Group("user-42"), Times.Once);
    }

    [Test]
    public void NotificarGrupoAsync_CuandoSignalRFalla_NoLanzaExcepcion()
    {
        // Arrange
        _proxyMock
            .Setup(p => p.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Hub caído"));

        // Act + Assert: un fallo de notificación solo se registra, no rompe la operación
        Assert.DoesNotThrowAsync(async () => await _service.NotifyGroupAsync("grupo", Notificacion));
    }
}

/// <summary>
/// Tests de <see cref="RedisCache"/> con la conexión de Redis simulada (IConnectionMultiplexer, IDatabase, IServer).
/// Así comprobamos la serialización JSON y las llamadas a Redis sin necesitar un servidor.
/// </summary>
[TestFixture]
public class RedisCacheTests
{
    private Mock<IConnectionMultiplexer> _redisMock = null!;
    private Mock<IDatabase> _dbMock = null!;
    private RedisCache _cache = null!;

    private record Dato(string Nombre, int Valor);

    [SetUp]
    public void SetUp()
    {
        _dbMock = new Mock<IDatabase>();
        _redisMock = new Mock<IConnectionMultiplexer>();
        _redisMock
            .Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object?>()))
            .Returns(_dbMock.Object);

        _cache = new RedisCache(_redisMock.Object);
    }

    [Test]
    public async Task ObtenerAsync_CuandoClaveExiste_DeserializaJson()
    {
        // Arrange
        var json = JsonSerializer.Serialize(new Dato("coche", 3));
        _dbMock
            .Setup(d => d.StringGetAsync((RedisKey)"clave", It.IsAny<CommandFlags>()))
            .ReturnsAsync((RedisValue)json);

        // Act
        var result = await _cache.GetTAsync<Dato>("clave");

        // Assert
        Assert.That(result, Is.EqualTo(new Dato("coche", 3)));
    }

    [Test]
    public async Task ObtenerAsync_CuandoClaveNoExiste_DevuelveValorPorDefecto()
    {
        // Arrange
        _dbMock
            .Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisValue.Null);

        // Act
        var result = await _cache.GetTAsync<Dato>("no-existe");

        // Assert
        Assert.That(result, Is.Null);
    }

    // Sin expiración explícita se usan 10 minutos por defecto
    [TestCase(null, 10)]
    [TestCase(2, 2)]
    public async Task EstablecerAsync_SerializaValorConExpiracion(int? minutos, int minutosEsperados)
    {
        // Act
        TimeSpan? expiracion = minutos is null ? null : TimeSpan.FromMinutes(minutos.Value);
        await _cache.SetAsync("clave", new Dato("coche", 3), expiracion);

        // Assert: StringSetAsync tiene muchas sobrecargas, así que revisamos la invocación registrada por Moq
        var llamada = _dbMock.Invocations.Single(i => i.Method.Name == nameof(IDatabase.StringSetAsync));
        Assert.Multiple(() =>
        {
            Assert.That((string)(RedisKey)llamada.Arguments[0], Is.EqualTo("clave"));
            Assert.That((string?)(RedisValue)llamada.Arguments[1], Does.Contain("\"Nombre\":\"coche\""));
            Assert.That(TieneExpiracion(llamada.Arguments, TimeSpan.FromMinutes(minutosEsperados)), Is.True);
        });
    }

    [Test]
    public async Task EliminarAsync_BorraLaClave()
    {
        // Act
        await _cache.RemoveAsync("clave");

        // Assert
        _dbMock.Verify(d => d.KeyDeleteAsync((RedisKey)"clave", It.IsAny<CommandFlags>()), Times.Once);
    }

    [Test]
    public async Task LimpiarAsync_BorraClavesSoloDeServidoresConectadosConClaves()
    {
        // Arrange: tres servidores → desconectado, conectado sin claves y conectado con claves
        var ep1 = new DnsEndPoint("redis1", 6379);
        var ep2 = new DnsEndPoint("redis2", 6379);
        var ep3 = new DnsEndPoint("redis3", 6379);

        _redisMock.Setup(r => r.GetEndPoints(It.IsAny<bool>())).Returns([ep1, ep2, ep3]);
        _redisMock.Setup(r => r.GetServer(ep1, It.IsAny<object?>())).Returns(CrearServidor(false));
        _redisMock.Setup(r => r.GetServer(ep2, It.IsAny<object?>())).Returns(CrearServidor(true));
        _redisMock.Setup(r => r.GetServer(ep3, It.IsAny<object?>())).Returns(CrearServidor(true, "a", "b"));

        // Act
        await _cache.ClearAsync();

        // Assert: solo se borra una vez, con las dos claves del tercer servidor
        _dbMock.Verify(d => d.KeyDeleteAsync(
                It.Is<RedisKey[]>(k => k.Length == 2),
                It.IsAny<CommandFlags>()),
            Times.Once);
    }

    private static IServer CrearServidor(bool conectado, params string[] claves)
    {
        var server = new Mock<IServer>();
        server.SetupGet(s => s.IsConnected).Returns(conectado);
        server
            .Setup(s => s.Keys(It.IsAny<int>(), It.IsAny<RedisValue>(), It.IsAny<int>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CommandFlags>()))
            .Returns(claves.Select(c => (RedisKey)c));
        return server.Object;
    }

    /// <summary>
    /// Comprueba si entre los argumentos de StringSetAsync está la expiración esperada, sea cual sea
    /// la sobrecarga que eligió el compilador (TimeSpan? o el tipo Expiration de StackExchange.Redis 3.x).
    /// </summary>
    private static bool TieneExpiracion(IReadOnlyList<object?> argumentos, TimeSpan esperada) =>
        argumentos.Any(arg =>
            (arg is TimeSpan ts && ts == esperada) ||
            (arg is Expiration exp && exp.Equals(new Expiration(esperada))));
}