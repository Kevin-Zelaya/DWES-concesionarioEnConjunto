using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Moq;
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
    public async Task NotifyAdminsAsync_SendsToAdminsGroup()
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
    public async Task NotifyUserAsync_SendsToUserGroup()
    {
        // Act
        await _service.NotifyUserAsync("42", Notificacion);

        // Assert: el grupo personal de cada usuario es "user-{id}"
        _clientsMock.Verify(c => c.Group("user-42"), Times.Once);
    }

    [Test]
    public void NotifyGroupAsync_WhenSignalRFails_DoesNotThrow()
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
/// Tests del hub <see cref="CocheHubs"/>. Un Hub se puede instanciar a mano y asignarle
/// Context, Groups y Clients simulados, sin levantar un servidor SignalR.
/// </summary>
[TestFixture]
public class CocheHubsTests
{
    private Mock<IGroupManager> _groupsMock = null!;
    private Mock<ISingleClientProxy> _callerMock = null!;
    private Mock<HubCallerContext> _contextMock = null!;
    private CocheHubs _hub = null!;

    [SetUp]
    public void SetUp()
    {
        _groupsMock = new Mock<IGroupManager>();
        _callerMock = new Mock<ISingleClientProxy>();

        var clientsMock = new Mock<IHubCallerClients>();
        clientsMock.SetupGet(c => c.Caller).Returns(_callerMock.Object);

        _contextMock = new Mock<HubCallerContext>();
        _contextMock.SetupGet(c => c.ConnectionId).Returns("conexion-1");

        _hub = new CocheHubs
        {
            Context = _contextMock.Object,
            Groups = _groupsMock.Object,
            Clients = clientsMock.Object
        };
    }

    [TearDown]
    public void TearDown() => _hub.Dispose();

    private void ConfigurarUsuario(params Claim[] claims) =>
        _contextMock.SetupGet(c => c.User).Returns(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")));

    [Test]
    public async Task OnConnectedAsync_WhenAdminWithId_JoinsPersonalAndAdminGroups()
    {
        // Arrange
        ConfigurarUsuario(
            new Claim(JwtRegisteredClaimNames.Sub, "7"),
            new Claim(JwtRegisteredClaimNames.Email, "admin@test.local"),
            new Claim(ClaimTypes.Role, "ADMIN"));

        // Act
        await _hub.OnConnectedAsync();

        // Assert
        _groupsMock.Verify(g => g.AddToGroupAsync("conexion-1", "user-7", It.IsAny<CancellationToken>()), Times.Once);
        _groupsMock.Verify(g => g.AddToGroupAsync("conexion-1", "admins", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task OnConnectedAsync_WhenNoUser_JoinsNoGroup()
    {
        // Arrange: conexión sin usuario (Context.User == null) → userId vacío y no admin
        _contextMock.SetupGet(c => c.User).Returns((ClaimsPrincipal?)null);

        // Act
        await _hub.OnConnectedAsync();

        // Assert
        _groupsMock.Verify(g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task OnConnectedAsync_WhenUserIsNotAdminAndHasNoId_JoinsNoGroup()
    {
        // Arrange: usuario autenticado sin "sub" ni rol ADMIN
        ConfigurarUsuario(new Claim(JwtRegisteredClaimNames.Email, "cliente@test.local"));

        // Act
        await _hub.OnConnectedAsync();

        // Assert
        _groupsMock.Verify(g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void OnDisconnectedAsync_DoesNotThrow()
    {
        // Arrange
        ConfigurarUsuario(new Claim(ClaimTypes.NameIdentifier, "7"));

        // Act + Assert
        Assert.DoesNotThrowAsync(async () => await _hub.OnDisconnectedAsync(null));
    }

    [Test]
    public void OnDisconnectedAsync_WhenNoUser_DoesNotThrow()
    {
        _contextMock.SetupGet(c => c.User).Returns((ClaimsPrincipal?)null);
        Assert.DoesNotThrowAsync(async () => await _hub.OnDisconnectedAsync(new Exception("desconexión")));
    }

    [Test]
    public async Task JoinCategoriaGroup_WhenIdIsValid_JoinsGroupAndNotifiesCaller()
    {
        // Act
        await _hub.JoinCategoriaGroup(3);

        // Assert
        _groupsMock.Verify(g => g.AddToGroupAsync("conexion-1", "categoria-3", It.IsAny<CancellationToken>()), Times.Once);
        _callerMock.Verify(c => c.SendCoreAsync(
                "JoinedGroup",
                It.Is<object?[]>(a => (string)a[0]! == "categoria-3"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task LeaveCategoriaGroup_WhenIdIsValid_LeavesGroupAndNotifiesCaller()
    {
        // Act
        await _hub.LeaveCategoriaGroup(3);

        // Assert
        _groupsMock.Verify(g => g.RemoveFromGroupAsync("conexion-1", "categoria-3", It.IsAny<CancellationToken>()), Times.Once);
        _callerMock.Verify(c => c.SendCoreAsync("LeftGroup", It.IsAny<object?[]>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // Un id de categoría 0 o negativo se ignora (return al principio del método)
    [TestCase(0)]
    [TestCase(-1)]
    public async Task JoinAndLeave_WhenIdIsNotPositive_DoNothing(long id)
    {
        // Act
        await _hub.JoinCategoriaGroup(id);
        await _hub.LeaveCategoriaGroup(id);

        // Assert
        _groupsMock.VerifyNoOtherCalls();
        _callerMock.VerifyNoOtherCalls();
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
    public async Task GetTAsync_WhenKeyExists_DeserializesJson()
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
    public async Task GetTAsync_WhenKeyDoesNotExist_ReturnsDefault()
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
    public async Task SetAsync_SerializesValueWithExpiration(int? minutos, int minutosEsperados)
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
    public async Task RemoveAsync_DeletesKey()
    {
        // Act
        await _cache.RemoveAsync("clave");

        // Assert
        _dbMock.Verify(d => d.KeyDeleteAsync((RedisKey)"clave", It.IsAny<CommandFlags>()), Times.Once);
    }

    [Test]
    public async Task ClearAsync_DeletesKeysOnlyFromConnectedServersWithKeys()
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
