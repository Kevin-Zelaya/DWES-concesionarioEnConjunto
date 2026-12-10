using System.Security.Claims;
using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace APIAlquilerVehiculos.Test.Services.Test.Hubs;

[TestFixture]
public class CocheHubsTests
{
    [TestCase(Roles.Administrador, 1)]
    [TestCase(Roles.Cliente, 0)]
    public async Task OnConnectedAsync_SoloAñadeAlGrupoDeAdminsALosAdministradores(
        string rol, int veces)
    {
        var usuario = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "1"), new Claim("role", rol)], "test", "name", "role"));
        var contexto = new Mock<HubCallerContext>();
        contexto.Setup(x => x.User).Returns(usuario);
        contexto.Setup(x => x.ConnectionId).Returns("conexion");
        var grupos = new Mock<IGroupManager>();

        using var hub = new CocheHubs();
        hub.Context = contexto.Object;
        hub.Groups = grupos.Object;

        await hub.OnConnectedAsync();

        grupos.Verify(
            x => x.AddToGroupAsync("conexion", "admins", It.IsAny<CancellationToken>()),
            Times.Exactly(veces));
        grupos.Verify(
            x => x.AddToGroupAsync("conexion", "user-1", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
