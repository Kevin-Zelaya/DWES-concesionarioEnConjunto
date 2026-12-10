using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Dtos.Usuarios;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Usuarios;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using IdentityUserManager = Microsoft.AspNetCore.Identity.UserManager<APIAlquilerVehiculos.Models.Usuarios.Usuario>;
using IdentityUserStore = Microsoft.AspNetCore.Identity.IUserStore<APIAlquilerVehiculos.Models.Usuarios.Usuario>;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Services.Test.Usuarios;

[TestFixture]
public class UsuarioServiceTests
{
    private PostgreSqlContainer _postgresContainer = null!;
    private AppDbContext _dbContext = null!;
    private Mock<IdentityUserManager> _userManagerMock = null!;
    private Mock<ICache> _cacheMock = null!;
    private Mock<ILogger<UsuarioService>> _loggerMock = null!;
    private UsuarioService _service = null!;
    
    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgresContainer = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("TestDBPostrege")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _postgresContainer.StartAsync();
    }
    
    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _postgresContainer.DisposeAsync();
    }
    
    [SetUp]
    public async Task SetUp()
    {
     
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgresContainer.GetConnectionString())
            .Options;

        _dbContext = new AppDbContext(options);
        await _dbContext.Database.EnsureDeletedAsync();
        await _dbContext.Database.EnsureCreatedAsync();

        // Limpiamos datos previos para aislar cada prueba
        _dbContext.UserRoles.RemoveRange(_dbContext.UserRoles);
        _dbContext.Roles.RemoveRange(_dbContext.Roles);
        _dbContext.Clientes.RemoveRange(_dbContext.Clientes);
        _dbContext.Trabajadores.RemoveRange(_dbContext.Trabajadores);
        _dbContext.Users.RemoveRange(_dbContext.Users);
        await _dbContext.SaveChangesAsync();

        _loggerMock = new Mock<ILogger<UsuarioService>>();
        _cacheMock = new Mock<ICache>();

        var storeMock = new Mock<IdentityUserStore>();
        _userManagerMock = new Mock<IdentityUserManager>(
            storeMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _userManagerMock.Setup(um => um.Users).Returns(() => _dbContext.Users.AsQueryable());

        _service = new UsuarioService(
            _loggerMock.Object,
            _userManagerMock.Object,
            _dbContext,
            _cacheMock.Object);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.DisposeAsync();
    }

    #region GetPaginatedUsuariosAsync

    [Test]
    public async Task GetPaginatedUsuariosAsync_Devuelve_ListaVacia_Cuando_No_Hay_Usuarios()
    {
        // Act
        var result = await _service.GetPaginatedUsuariosAsync(1, 5, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
        result.Value.Count.Should().Be(0);
        result.Value.TotalPages.Should().Be(0);
        result.Value.HasPreviusPage.Should().BeFalse();
        result.Value.HasNextPage.Should().BeFalse();
    }

    [Test]
    public async Task GetPaginatedUsuariosAsync_Devuelve_PrimeraPagina_Cuando_Parametros_Son_Validos()
    {
        // Arrange
        await CrearUsuarioAsync("u1@test.com", "600111111");
        await CrearUsuarioAsync("u2@test.com", "600222222");
        await CrearUsuarioAsync("u3@test.com", "600333333");

        // Act
        var result = await _service.GetPaginatedUsuariosAsync(1, 2, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().HaveCount(2);
        result.Value.Count.Should().Be(3);
        result.Value.TotalPages.Should().Be(2);
        result.Value.HasPreviusPage.Should().BeFalse();
        result.Value.HasNextPage.Should().BeTrue();
    }

    [Test]
    public async Task GetPaginatedUsuariosAsync_Devuelve_SegundaPagina_Con_Navegacion_Correcta()
    {
        // Arrange
        await CrearUsuarioAsync("u1@test.com", null);
        await CrearUsuarioAsync("u2@test.com", null);
        await CrearUsuarioAsync("u3@test.com", null);

        // Act
        var result = await _service.GetPaginatedUsuariosAsync(2, 2, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().HaveCount(1);
        result.Value.Count.Should().Be(3);
        result.Value.TotalPages.Should().Be(2);
        result.Value.HasPreviusPage.Should().BeTrue();
        result.Value.HasNextPage.Should().BeFalse();
    }

    [Test]
    public async Task GetPaginatedUsuariosAsync_Normaliza_Valores_Cuando_PageNumber_Y_PageSize_Son_Menores_A_Uno()
    {
        // Arrange
        await CrearUsuarioAsync("u1@test.com", null);
        await CrearUsuarioAsync("u2@test.com", null);

        // Act
        var result = await _service.GetPaginatedUsuariosAsync(0, -5, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().HaveCount(2);
        result.Value.Count.Should().Be(2);
        result.Value.TotalPages.Should().Be(1);
        result.Value.HasPreviusPage.Should().BeFalse();
        result.Value.HasNextPage.Should().BeFalse();
    }

    [Test]
    public async Task GetPaginatedUsuariosAsync_Mapea_Datos_De_Cliente_Activo_E_Inactivo()
    {
        // Arrange
        var uActivo = await CrearUsuarioAsync("cliente.activo@test.com", "611111111");
        var uInactivo = await CrearUsuarioAsync("cliente.inactivo@test.com", "622222222");

        _dbContext.Clientes.AddRange(
            new Cliente { IdUsuario =uActivo.Id, Nombre = "Ana", Apellidos = "López", IsActivo = true },
            new Cliente { IdUsuario = uInactivo.Id, Nombre = "Luis", Apellidos = "Ruiz", IsActivo = false }
        );
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.GetPaginatedUsuariosAsync(1, 10, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var dtoActivo = result.Value.Items.Single(x => x.Id == uActivo.Id);
        dtoActivo.Nombre.Should().Be("Ana");
        dtoActivo.Apellidos.Should().Be("López");
        dtoActivo.TipoUsuario.Should().Be("Cliente");
        dtoActivo.IsActivo.Should().BeTrue();

        var dtoInactivo = result.Value.Items.Single(x => x.Id == uInactivo.Id);
        dtoInactivo.Nombre.Should().Be("Luis");
        dtoInactivo.Apellidos.Should().Be("Ruiz");
        dtoInactivo.TipoUsuario.Should().Be("Cliente");
        dtoInactivo.IsActivo.Should().BeFalse();
    }

    [Test]
    public async Task GetPaginatedUsuariosAsync_Mapea_Datos_De_Trabajador_Y_Rol()
    {
        // Arrange
        var usuario = await CrearUsuarioAsync("trabajador@test.com", "633333333");
        var rol = new IdentityRole<long> { Name = "Trabajador", NormalizedName = "TRABAJADOR" };
        _dbContext.Roles.Add(rol);
        await _dbContext.SaveChangesAsync();

        _dbContext.UserRoles.Add(new IdentityUserRole<long> { UserId = usuario.Id, RoleId = rol.Id });
        _dbContext.Trabajadores.Add(new Trabajador
        {
            IdUsuario = usuario.Id,
            Nombre = "Carlos",
            Apellidos = "Martín",
            Dni = "12345678Z",
            TipoTrabajador = TipoTrabajador.Mecanico,
            IsActivo = true
        });
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _service.GetPaginatedUsuariosAsync(1, 10, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var dto = result.Value.Items.Single();
        dto.Nombre.Should().Be("Carlos");
        dto.Apellidos.Should().Be("Martín");
        dto.TipoUsuario.Should().Be("Trabajador");
        dto.Rol.Should().Be("Trabajador");
        dto.IsActivo.Should().BeTrue();
    }

    [Test]
    public async Task GetPaginatedUsuariosAsync_Usa_Valores_Por_Defecto_Cuando_Usuario_No_Tiene_Cliente_Ni_Trabajador()
    {
        // Arrange
        var usuario = await CrearUsuarioAsync("admin@test.com", null);

        // Act
        var result = await _service.GetPaginatedUsuariosAsync(1, 10, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var dto = result.Value.Items.Single(x => x.Id == usuario.Id);
        dto.Nombre.Should().BeEmpty();
        dto.Apellidos.Should().BeEmpty();
        dto.TipoUsuario.Should().Be("Usuario");
        dto.Rol.Should().BeEmpty();
        dto.IsActivo.Should().BeTrue();
        dto.Telefono.Should().BeNull();
    }

    #endregion

    #region GetByIdAsync

    [Test]
    public async Task GetByIdAsync_Devuelve_NotFound_Cuando_Id_Es_Menor_O_Igual_A_Cero()
    {
        // Act
        var resultCero = await _service.GetByIdAsync(0, CancellationToken.None);
        var resultNegativo = await _service.GetByIdAsync(-3, CancellationToken.None);

        // Assert
        resultCero.IsFailure.Should().BeTrue();
        resultCero.Error.Should().BeOfType<NotFoundError>();
        resultNegativo.IsFailure.Should().BeTrue();
        resultNegativo.Error.Should().BeOfType<NotFoundError>();
        _cacheMock.Verify(c => c.GetTAsync<UsuarioDetalleDto>(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task GetByIdAsync_Devuelve_UsuarioDesdeCache_Cuando_Existe_En_Cache()
    {
        // Arrange
        var cachedDto = new UsuarioDetalleDto(
            Id: 50,
            Email: "cache@test.com",
            NombreYApellidos: "Elena Gómez",
            Telefono: "699999999",
            Rol: "Cliente",
            TipoUsuario: "Cliente",
            IsActivo: true,
            CreatedAt: DateTime.UtcNow.AddDays(-5),
            UpdatedAt: null, 
            DeletedAt: null);

        _cacheMock.Setup(c => c.GetTAsync<UsuarioDetalleDto>("usuario:50"))
            .ReturnsAsync(cachedDto);

        // Act
        var result = await _service.GetByIdAsync(50, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(cachedDto);
        _cacheMock.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<UsuarioDetalleDto>()), Times.Never);
    }

    [Test]
    public async Task GetByIdAsync_Devuelve_NotFound_Cuando_Usuario_No_Existe_En_Bd()
    {
        // Arrange
        _cacheMock.Setup(c => c.GetTAsync<UsuarioDetalleDto>("usuario:999"))
            .ReturnsAsync((UsuarioDetalleDto?)null);

        // Act
        var result = await _service.GetByIdAsync(999, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<NotFoundError>();
        _cacheMock.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<UsuarioDetalleDto>()), Times.Never);
    }

    [Test]
    public async Task GetByIdAsync_Devuelve_Detalle_De_Cliente_Y_Guarda_En_Cache()
    {
        // Arrange
        var usuario = await CrearUsuarioAsync("cliente@test.com", "644444444");
        var rol = new IdentityRole<long> { Name = "Cliente", NormalizedName = "CLIENTE" };
        _dbContext.Roles.Add(rol);
        await _dbContext.SaveChangesAsync();

        var updated = DateTime.UtcNow;
        _dbContext.UserRoles.Add(new IdentityUserRole<long> { UserId = usuario.Id, RoleId = rol.Id });
        _dbContext.Clientes.Add(new Cliente
        {
            IdUsuario = usuario.Id,
            Nombre = "Marta",
            Apellidos = "Sanz",
            IsActivo = false,
            UpdatedAt = updated
        });
        await _dbContext.SaveChangesAsync();

        _cacheMock.Setup(c => c.GetTAsync<UsuarioDetalleDto>($"usuario:{usuario.Id}"))
            .ReturnsAsync((UsuarioDetalleDto?)null);

        // Act
        var result = await _service.GetByIdAsync(usuario.Id, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(usuario.Id);
        result.Value.Email.Should().Be("cliente@test.com");
        result.Value.NombreYApellidos.Should().Be("Marta Sanz");
        result.Value.Telefono.Should().Be("644444444");
        result.Value.Rol.Should().Be("Cliente");
        result.Value.TipoUsuario.Should().Be("Cliente");
        result.Value.IsActivo.Should().BeFalse();
        result.Value.UpdatedAt.Should().NotBeNull();
        _cacheMock.Verify(c => c.SetAsync($"usuario:{usuario.Id}", It.IsAny<UsuarioDetalleDto>()), Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_Devuelve_Detalle_De_Trabajador_Cuando_Es_Trabajador()
    {
        // Arrange
        var usuario = await CrearUsuarioAsync("empleado@test.com", "655555555");
        _dbContext.Trabajadores.Add(new Trabajador
        {
            IdUsuario = usuario.Id,
            Nombre = "Diego",
            Apellidos = "Pérez",
            Dni = "12345678Z",
            TipoTrabajador = TipoTrabajador.Mecanico,
            IsActivo = true
        });
        await _dbContext.SaveChangesAsync();

        _cacheMock.Setup(c => c.GetTAsync<UsuarioDetalleDto>($"usuario:{usuario.Id}"))
            .ReturnsAsync((UsuarioDetalleDto?)null);

        // Act
        var result = await _service.GetByIdAsync(usuario.Id, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.NombreYApellidos.Should().Be("Diego Pérez");
        result.Value.TipoUsuario.Should().Be("Trabajador");
        result.Value.IsActivo.Should().BeTrue();
    }

    [Test]
    public async Task GetByIdAsync_Devuelve_Detalle_Admin_Cuando_No_Tiene_Cliente_Ni_Trabajador()
    {
        // Arrange
        var usuario = await CrearUsuarioAsync("root@test.com", null);

        _cacheMock.Setup(c => c.GetTAsync<UsuarioDetalleDto>($"usuario:{usuario.Id}"))
            .ReturnsAsync((UsuarioDetalleDto?)null);

        // Act
        var result = await _service.GetByIdAsync(usuario.Id, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.NombreYApellidos.Should().Be("Admin");
        result.Value.TipoUsuario.Should().Be("Admin");
        result.Value.IsActivo.Should().BeTrue();
        result.Value.UpdatedAt.Should().BeNull();
        result.Value.Rol.Should().BeEmpty();
    }

    #endregion

    private async Task<Usuario> CrearUsuarioAsync(string email, string? telefono)
    {
        var usuario = new Usuario
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PhoneNumber = telefono,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Users.Add(usuario);
        await _dbContext.SaveChangesAsync();
        return usuario;
    }
    
    #region UpdatePartialAsync

[Test]
public async Task UpdatePartialAsync_Devuelve_NotFound_Cuando_Id_Es_Cero_O_Negativo()
{
    // Act
    var resultCero = await _service.UpdatePartialAsync(0, CancellationToken.None);
    var resultNegativo = await _service.UpdatePartialAsync(-10, CancellationToken.None);

    // Assert
    resultCero.IsFailure.Should().BeTrue();
    resultCero.Error.Should().BeOfType<NotFoundError>();
    resultNegativo.IsFailure.Should().BeTrue();
    resultNegativo.Error.Should().BeOfType<NotFoundError>();

    _cacheMock.Verify(c => c.RemoveAsync(It.IsAny<string>()), Times.Never);
}

[Test]
public async Task UpdatePartialAsync_Devuelve_NotFound_Cuando_Usuario_No_Existe()
{
    // Act
    var result = await _service.UpdatePartialAsync(9999, CancellationToken.None);

    // Assert
    result.IsFailure.Should().BeTrue();
    result.Error.Should().BeOfType<NotFoundError>();
    _cacheMock.Verify(c => c.RemoveAsync(It.IsAny<string>()), Times.Never);
}

[Test]
public async Task UpdatePartialAsync_Devuelve_NotFound_Cuando_Usuario_No_Tiene_Cliente_Ni_Trabajador()
{
    // Arrange: usuario sin perfil de Cliente ni Trabajador (ej. Admin puro)
    var usuario = await CrearUsuarioAsync("solo.admin@test.com", null);

    // Act
    var result = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);

    // Assert
    result.IsFailure.Should().BeTrue();
    result.Error.Should().BeOfType<NotFoundError>();
    _cacheMock.Verify(c => c.RemoveAsync(It.IsAny<string>()), Times.Never);
}

[Test]
public async Task UpdatePartialAsync_Devuelve_Error_Cuando_Cliente_Ya_Esta_Activo()
{
    // Arrange
    var usuario = await CrearUsuarioAsync("cliente.activo@test.com", "610101010");
    var fechaEliminacionPrevia = DateTime.UtcNow.AddDays(-2);
    var fechaActualizacionPrevia = DateTime.UtcNow.AddDays(-1);

    _dbContext.Clientes.Add(new Cliente
    {
        IdUsuario = usuario.Id,
        Nombre = "Laura",
        Apellidos = "Gómez",
        IsActivo = true,
        DeletedAt = fechaEliminacionPrevia,
        UpdatedAt = fechaActualizacionPrevia
    });
    await _dbContext.SaveChangesAsync();

    // Act
    var result = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);

    // Assert
    result.IsFailure.Should().BeTrue();
    result.Error.Should().NotBeNull();

    // Verifica que no se modificó ni se invalidó la caché
    var clienteEnBd = await _dbContext.Clientes
        .IgnoreQueryFilters()
        .SingleAsync(c => c.IdUsuario == usuario.Id);
    clienteEnBd.IsActivo.Should().BeTrue();
    clienteEnBd.DeletedAt.Should().BeCloseTo(fechaEliminacionPrevia, TimeSpan.FromSeconds(1));
    clienteEnBd.UpdatedAt.Should().BeCloseTo(fechaActualizacionPrevia, TimeSpan.FromSeconds(1));

    _cacheMock.Verify(c => c.RemoveAsync(It.IsAny<string>()), Times.Never);
}

[Test]
public async Task UpdatePartialAsync_Devuelve_Error_Cuando_Trabajador_Ya_Esta_Activo()
{
    // Arrange
    var usuario = await CrearUsuarioAsync("trabajador.activo@test.com", "620202020");

    _dbContext.Trabajadores.Add(new Trabajador
    {
        IdUsuario = usuario.Id,
        Nombre = "Javier",
        Apellidos = "Sánchez",
        Dni = "87654321X",
        TipoTrabajador = TipoTrabajador.Mecanico,
        IsActivo = true,
        DeletedAt = null,
        UpdatedAt = null
    });
    await _dbContext.SaveChangesAsync();

    // Act
    var result = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);

    // Assert
    result.IsFailure.Should().BeTrue();
    result.Error.Should().NotBeNull();
    _cacheMock.Verify(c => c.RemoveAsync(It.IsAny<string>()), Times.Never);
}

[Test]
public async Task UpdatePartialAsync_Reactiva_Cliente_Inactivo_Limpia_DeletedAt_Actualiza_UpdatedAt_Y_Borra_Cache()
{
    // Arrange
    var usuario = await CrearUsuarioAsync("cliente.baja@test.com", "630303030");
    var rol = new IdentityRole<long> { Name = "Cliente", NormalizedName = "CLIENTE" };
    _dbContext.Roles.Add(rol);
    await _dbContext.SaveChangesAsync();

    _dbContext.UserRoles.Add(new IdentityUserRole<long> { UserId = usuario.Id, RoleId = rol.Id });
    _dbContext.Clientes.Add(new Cliente
    {
        IdUsuario = usuario.Id,
        Nombre = "Sofía",
        Apellidos = "Navarro",
        IsActivo = false,
        DeletedAt = DateTime.UtcNow.AddDays(-10),
        UpdatedAt = DateTime.UtcNow.AddDays(-10)
    });
    await _dbContext.SaveChangesAsync();

    var antesDeActivar = DateTime.UtcNow;

    // Act
    var result = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);

    // Assert
    result.IsSuccess.Should().BeTrue();
    result.Value.Id.Should().Be(usuario.Id);
    result.Value.Email.Should().Be("cliente.baja@test.com");
    result.Value.NombreYApellidos.Should().Be("Sofía Navarro");
    result.Value.Telefono.Should().Be("630303030");
    result.Value.TipoUsuario.Should().Be("Cliente");
    result.Value.Rol.Should().Be("Cliente");
    result.Value.IsActivo.Should().BeTrue();
    result.Value.DeletedAt.Should().BeNull();
    result.Value.UpdatedAt.Should().NotBeNull();
    result.Value.UpdatedAt!.Value.Should().BeOnOrAfter(antesDeActivar.AddSeconds(-1));

    var clienteEnBd = await _dbContext.Clientes
        .IgnoreQueryFilters()
        .SingleAsync(c => c.IdUsuario == usuario.Id);
    clienteEnBd.IsActivo.Should().BeTrue();
    clienteEnBd.DeletedAt.Should().BeNull();
    clienteEnBd.UpdatedAt.Should().NotBeNull();

    _cacheMock.Verify(c => c.RemoveAsync($"usuario:{usuario.Id}"), Times.Once);
}

[Test]
public async Task UpdatePartialAsync_Reactiva_Trabajador_Inactivo_Limpia_DeletedAt_Actualiza_UpdatedAt_Y_Borra_Cache()
{
    // Arrange
    var usuario = await CrearUsuarioAsync("trabajador.baja@test.com", "640404040");
    var rol = new IdentityRole<long> { Name = "Trabajador", NormalizedName = "TRABAJADOR" };
    _dbContext.Roles.Add(rol);
    await _dbContext.SaveChangesAsync();

    _dbContext.UserRoles.Add(new IdentityUserRole<long> { UserId = usuario.Id, RoleId = rol.Id });
    _dbContext.Trabajadores.Add(new Trabajador
    {
        IdUsuario = usuario.Id,
        Nombre = "Pedro",
        Apellidos = "Díaz",
        Dni = "11223344M",
        TipoTrabajador = TipoTrabajador.Mecanico,
        IsActivo = false,
        DeletedAt = DateTime.UtcNow.AddDays(-7),
        UpdatedAt = DateTime.UtcNow.AddDays(-7)
    });
    await _dbContext.SaveChangesAsync();

    var antesDeActivar = DateTime.UtcNow;

    // Act
    var result = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);

    // Assert
    result.IsSuccess.Should().BeTrue();
    result.Value.Id.Should().Be(usuario.Id);
    result.Value.Email.Should().Be("trabajador.baja@test.com");
    result.Value.NombreYApellidos.Should().Be("Pedro Díaz");
    result.Value.Telefono.Should().Be("640404040");
    result.Value.TipoUsuario.Should().Be("Trabajador");
    result.Value.Rol.Should().Be("Trabajador");
    result.Value.IsActivo.Should().BeTrue();
    result.Value.DeletedAt.Should().BeNull();
    result.Value.UpdatedAt.Should().NotBeNull();
    result.Value.UpdatedAt!.Value.Should().BeOnOrAfter(antesDeActivar.AddSeconds(-1));

    var trabajadorEnBd = await _dbContext.Trabajadores
        .IgnoreQueryFilters()
        .SingleAsync(t => t.IdUsuario == usuario.Id);
    trabajadorEnBd.IsActivo.Should().BeTrue();
    trabajadorEnBd.DeletedAt.Should().BeNull();
    trabajadorEnBd.UpdatedAt.Should().NotBeNull();

    _cacheMock.Verify(c => c.RemoveAsync($"usuario:{usuario.Id}"), Times.Once);
}

[Test]
public async Task UpdatePartialAsync_Devuelve_Rol_Vacio_Cuando_Usuario_No_Tiene_Rol_Asignado()
{
    // Arrange
    var usuario = await CrearUsuarioAsync("sin.rol@test.com", null);
    _dbContext.Clientes.Add(new Cliente
    {
        IdUsuario = usuario.Id,
        Nombre = "Lucía",
        Apellidos = "Ortega",
        IsActivo = false,
        DeletedAt = DateTime.UtcNow.AddDays(-3)
    });
    await _dbContext.SaveChangesAsync();

    // Act
    var result = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);

    // Assert
    result.IsSuccess.Should().BeTrue();
    result.Value.Rol.Should().BeEmpty();
    result.Value.IsActivo.Should().BeTrue();
    result.Value.DeletedAt.Should().BeNull();
}

[Test]
public async Task UpdatePartialAsync_No_Modifica_Otros_Usuarios_Existentes()
{
    // Arrange
    var uObjetivo = await CrearUsuarioAsync("objetivo@test.com", "650505050");
    var uOtro = await CrearUsuarioAsync("otro@test.com", "660606060");

    _dbContext.Clientes.AddRange(
        new Cliente
        {
            IdUsuario = uObjetivo.Id,
            Nombre = "Objetivo",
            Apellidos = "Uno",
            IsActivo = false,
            DeletedAt = DateTime.UtcNow.AddDays(-1)
        },
        new Cliente
        {
            IdUsuario = uOtro.Id,
            Nombre = "Otro",
            Apellidos = "Dos",
            IsActivo = false,
            DeletedAt = DateTime.UtcNow.AddDays(-1)
        }
    );
    await _dbContext.SaveChangesAsync();

    // Act
    var result = await _service.UpdatePartialAsync(uObjetivo.Id, CancellationToken.None);

    // Assert
    result.IsSuccess.Should().BeTrue();

    var otroCliente = await _dbContext.Clientes
        .IgnoreQueryFilters()
        .SingleAsync(c => c.IdUsuario == uOtro.Id);
    otroCliente.IsActivo.Should().BeFalse();
    otroCliente.DeletedAt.Should().NotBeNull();
}

[Test]
public async Task UpdatePartialAsync_Permite_Consultar_De_Nuevo_Tras_Reactivar_Y_Refresca_Cache()
{
    // Arrange
    var usuario = await CrearUsuarioAsync("flujo@test.com", "670707070");
    _dbContext.Clientes.Add(new Cliente
    {
        IdUsuario = usuario.Id,
        Nombre = "Marcos",
        Apellidos = "Vega",
        IsActivo = false,
        DeletedAt = DateTime.UtcNow.AddDays(-4)
    });
    await _dbContext.SaveChangesAsync();

    _cacheMock.Setup(c => c.GetTAsync<UsuarioDetalleDto>($"usuario:{usuario.Id}"))
        .ReturnsAsync((UsuarioDetalleDto?)null);

    // Act
    var updateResult = await _service.UpdatePartialAsync(usuario.Id, CancellationToken.None);
    var getResult = await _service.GetByIdAsync(usuario.Id, CancellationToken.None);

    // Assert
    updateResult.IsSuccess.Should().BeTrue();
    getResult.IsSuccess.Should().BeTrue();
    getResult.Value.IsActivo.Should().BeTrue();
    getResult.Value.DeletedAt.Should().BeNull();
    _cacheMock.Verify(c => c.RemoveAsync($"usuario:{usuario.Id}"), Times.Once);
    _cacheMock.Verify(c => c.SetAsync($"usuario:{usuario.Id}", It.IsAny<UsuarioDetalleDto>()), Times.Once);
}

#endregion
}