using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.hubs;
using Microsoft.AspNetCore.SignalR;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Hubs;

[TestFixture]
public class CocheHubsTests
{
    private const string IdConexion = "conexion-1";
    private const string IdUsuario = "7";

    private Mock<IGroupManager> _gruposMock = null!;
    private Mock<IHubCallerClients> _clientesMock = null!;
    private Mock<ISingleClientProxy> _proxyClienteMock = null!;
    private CocheHubs _hub = null!;

    [SetUp]
    public void Configuracion()
    {
        _gruposMock = new Mock<IGroupManager>();
        _clientesMock = new Mock<IHubCallerClients>();
        _proxyClienteMock = new Mock<ISingleClientProxy>();

        _clientesMock
            .Setup(c => c.Caller)
            .Returns(_proxyClienteMock.Object);

        _hub = new CocheHubs
        {
            Groups = _gruposMock.Object,
            Clients = _clientesMock.Object
        };
    }

    [TearDown]
    public void Limpieza()
    {
        (_hub as IDisposable)?.Dispose();
    }

    [Test]
    public async Task AlConectar_SiendoAdminConId_SeUneAGrupoPersonalYAdmin()
    {
        ConfigurarUsuario(
            new Claim(JwtRegisteredClaimNames.Sub, IdUsuario),
            new Claim(JwtRegisteredClaimNames.Email, "admin@test.local"),
            new Claim(ClaimTypes.Role, Roles.Administrador));

        await _hub.OnConnectedAsync();

        _gruposMock.Verify(
            g => g.AddToGroupAsync(IdConexion, $"user-{IdUsuario}", It.IsAny<CancellationToken>()),
            Times.Once);
        _gruposMock.Verify(
            g => g.AddToGroupAsync(IdConexion, "admins", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task AlConectar_SiendoCliente_SeUneSoloAGrupoPersonal()
    {
        ConfigurarUsuario(
            new Claim(JwtRegisteredClaimNames.Sub, IdUsuario),
            new Claim(JwtRegisteredClaimNames.Email, "user@test.local"),
            new Claim(ClaimTypes.Role, Roles.Cliente));

        await _hub.OnConnectedAsync();

        _gruposMock.Verify(
            g => g.AddToGroupAsync(IdConexion, $"user-{IdUsuario}", It.IsAny<CancellationToken>()),
            Times.Once);
        _gruposMock.Verify(
            g => g.AddToGroupAsync(IdConexion, "admins", It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task AlConectar_SinIdDeUsuario_NoSeUneAGrupoPersonal()
    {
        ConfigurarUsuario(
            new Claim(JwtRegisteredClaimNames.Email, "sin-id@test.local"),
            new Claim(ClaimTypes.Role, Roles.Administrador));

        await _hub.OnConnectedAsync();

        _gruposMock.Verify(
            g => g.AddToGroupAsync(It.IsAny<string>(), It.Is<string>(n => n.StartsWith("user-")), It.IsAny<CancellationToken>()),
            Times.Never);
        _gruposMock.Verify(
            g => g.AddToGroupAsync(IdConexion, "admins", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task AlUnirseACategoria_SiendoValida_SeUneYNotificaAlCliente()
    {
        ConfigurarUsuario(new Claim(JwtRegisteredClaimNames.Sub, IdUsuario));

        await _hub.JoinCategoriaGroup(3);

        _gruposMock.Verify(
            g => g.AddToGroupAsync(IdConexion, "categoria-3", It.IsAny<CancellationToken>()),
            Times.Once);
            
        _proxyClienteMock.Verify(
            c => c.SendCoreAsync(
                "JoinedGroup",
                It.Is<object?[]>(args => args.Length == 1 && (string?)args[0] == "categoria-3"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task AlUnirseACategoria_SiendoInvalida_NoHaceNada()
    {
        ConfigurarUsuario(new Claim(JwtRegisteredClaimNames.Sub, IdUsuario));

        await _hub.JoinCategoriaGroup(0);

        _gruposMock.Verify(
            g => g.AddToGroupAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
            
        _proxyClienteMock.Verify(
            c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task AlSalirDeCategoria_SiendoValida_SaleYNotificaAlCliente()
    {
        ConfigurarUsuario(new Claim(JwtRegisteredClaimNames.Sub, IdUsuario));

        await _hub.LeaveCategoriaGroup(3);

        _gruposMock.Verify(
            g => g.RemoveFromGroupAsync(IdConexion, "categoria-3", It.IsAny<CancellationToken>()),
            Times.Once);
            
        _proxyClienteMock.Verify(
            c => c.SendCoreAsync(
                "LeftGroup",
                It.Is<object?[]>(args => args.Length == 1 && (string?)args[0] == "categoria-3"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task AlSalirDeCategoria_SiendoInvalida_NoHaceNada()
    {
        ConfigurarUsuario(new Claim(JwtRegisteredClaimNames.Sub, IdUsuario));

        await _hub.LeaveCategoriaGroup(-1);

        _gruposMock.Verify(
            g => g.RemoveFromGroupAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
            
        _proxyClienteMock.Verify(
            c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private void ConfigurarUsuario(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "TestAuth",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);

        var principal = new ClaimsPrincipal(identity);

        var contextMock = new Mock<HubCallerContext>();
        contextMock.SetupGet(c => c.User).Returns(principal);
        contextMock.SetupGet(c => c.ConnectionId).Returns(IdConexion);
        contextMock.SetupGet(c => c.UserIdentifier).Returns(IdUsuario);

        _hub.Context = contextMock.Object;
    }
}