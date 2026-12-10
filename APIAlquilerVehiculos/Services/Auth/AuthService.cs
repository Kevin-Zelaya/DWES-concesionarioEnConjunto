using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using APIAlquilerVehiculos.Dtos.Auth;
using APIAlquilerVehiculos.Dtos.Email;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Errors.Email;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Email;
using CSharpFunctionalExtensions;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace APIAlquilerVehiculos.Services.Auth;

/// <summary>
/// 
/// </summary>
/// <param name="validatorSignupAsync"></param>
/// <param name="userManager"></param>
/// <param name="signInManager"></param>
/// <param name="dbContext"></param>
/// <param name="configuration"></param>
/// <param name="logger"></param>
public class AuthService(IValidator<SignupDto> validatorSignupAsync, IValidator<UsuarioContrasenaDto> validatorCambioPassAsync,  UserManager<Usuario> userManager, SignInManager<Usuario> signInManager, AppDbContext dbContext, IConfiguration configuration, ILogger<AuthService> logger, ICache cache, INotificationEmailService notificationEmail) : IAuthService
{
    // UserManager<User> ==> gestiona CRUD de usuarios (crear, buscar, actualizar, eliminar, gestionar roles)
    // SignInManager<User> ==> gestiona las operaciones de login (verificar contraseña, bloqueo, login externo)
    
    private static string CacheKey(long id) => $"auth:{id}";
    
    /// <summary>
    /// Registra un nuevo cliente guardando el registro y creando el nuevo usuario Cliente 
    /// </summary>
    /// <param name="request">DTO de petición datos y contraseña del cliente.</param>
    /// <returns>Devuelve los datos del cliente sin la contraseña</returns>
   public async Task<Result<UsuarioResponseDto, DomainError>> SignupAsync(SignupDto request, CancellationToken cancellationToken)
    {
        var emailMejor = request.Email.Trim().ToLowerInvariant();
        // Ejecutamos FluentValidation
        var validationResult = await validatorSignupAsync.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errores = string.Join(" | ", validationResult.Errors.Select(e => e.ErrorMessage));
            logger.LogWarning("Validación fallida en registro: {Errores}", errores);
            
            return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.Validation(validationResult.ToDictionary()));
        }

        // Comprobaciones de unicidad en BD (Email, DNI, NIE o Pasaporte ya existentes)
        var dniNorm = request.Dni?.Trim().ToUpperInvariant();
        var nieNorm = request.Nie?.Trim().ToUpperInvariant();
        var pasaporteNorm = request.Pasaporte?.Trim().ToUpperInvariant();
        
        if (await dbContext.Clientes.AnyAsync(c =>
                (dniNorm != null && c.Dni == dniNorm) ||
                (nieNorm != null && c.Nie == nieNorm) ||
                (pasaporteNorm != null && c.Pasaporte == pasaporteNorm), cancellationToken))
        {
            var docDuplicado = dniNorm ?? nieNorm ?? pasaporteNorm ?? string.Empty;
            return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.DuplicateDocument(docDuplicado));
        }
        
        // Comprobamos que no existe otro Email identico
        if (await userManager.FindByEmailAsync(emailMejor) is not null)
        {
            logger.LogInformation("Email duplicado: {Email}", emailMejor);
            return Result.Failure<UsuarioResponseDto, DomainError>(
                AuthErrors.DuplicateEmail(emailMejor)
            );
        }
        
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var user = new Usuario
            {
                UserName = emailMejor,
                Email = emailMejor,
                PhoneNumber = request.Telefono,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, request.Contraseña);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                var erroresIdentity = result.Errors.Select(e => e.Description).ToList();
                logger.LogWarning("Error de registro de Cliente");
                return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.IdentityError(erroresIdentity)
                );
            }

            var roleResult = await userManager.AddToRoleAsync(user, Roles.Cliente);
            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                logger.LogError("No se pudo asignar el rol {Rol} al usuario {UserId}", Roles.Cliente, user.Id);

                return Result.Failure<UsuarioResponseDto, DomainError>(
                    AuthErrors.ErrorServer("Error interno al asignar los permisos del usuario.")
                );
            }

            var cliente = new Cliente
            {
                IdUsuario = user.Id,
                Nombre = request.Nombre,
                Apellidos = request.Apellidos,
                FechaNacimiento = DateTime.SpecifyKind(request.FechaNacimiento, DateTimeKind.Utc),
                Dni = request.Dni?.ToUpperInvariant(),
                Nie = request.Nie?.ToUpperInvariant(),
                Pasaporte = request.Pasaporte?.ToUpperInvariant(),
                NumeroPermisoConducir = request.NumeroPermisoConducir,
                CreatedAt = DateTime.UtcNow,
                IsActivo = true
            };

            dbContext.Clientes.Add(cliente);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation("Cliente {ClienteId} y Usuario {UserId} registrados correctamente", cliente.Id, user.Id);

            var newCliente = new UsuarioResponseDto(
                Id: user.Id,
                Email: user.Email ?? string.Empty,
                Telefono: user.PhoneNumber ?? string.Empty,
                Rol: Roles.Cliente,
                ClienteId: cliente.Id,
                TrabajadorId: null,
                CreatedAt: user.CreatedAt
            );

            var email = user.Email;
            if (string.IsNullOrWhiteSpace(email))
            {
                logger.LogError("Error inesperado durante el registro del cliente {UserId}: Email vacío", user.Id);
                return Result.Failure<UsuarioResponseDto, DomainError>(
                    AuthErrors.ErrorServer("Error interno: Email no cargado"));
            }
                
            try
            {
                // Enviar correo de bienvenida al nuevo cliente
                await notificationEmail.EnviarAsync(new NuevoClienteDto(
                    EmailDestino: email,
                    NombreCliente: cliente.Nombre
                ), cancellationToken);

                logger.LogInformation("Correo de bienvenida enviado a {Email}", user.Email);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "El usuario {UserId} se registró, pero falló el envío del correo a {Email}", user.Id, user.Email);
            }

            return Result.Success<UsuarioResponseDto, DomainError>(newCliente);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogError(ex, "Error inesperado durante el registro del cliente");
            return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.ErrorServer("Error inesperado durante el registro del cliente"));
        }
    }

    /// <summary>
    /// Autentica a un usuario con su correo electrónico y contraseña, verificando (ya sea usuario o trabajador) no haya sido dada de baja lógica.
    /// </summary>
    /// <param name="request">Email y contrasseña de usuario</param>
    /// <returns>
    /// Devuelve un token y su fecha de expicción, ademas de datos del usuario.
    /// Si no da errores 
    /// </returns>
    public async Task<Result<AuthResponseDto, DomainError>> LoginAsync(LoginDto request, CancellationToken cancellationToken)
    {
        // Cargamos Usuario junto con Cliente y Trabajador para evitar NullReferenceException y comprobar IsActivo
        var user = await userManager.Users
            .IgnoreQueryFilters()
            .Include(u => u.Cliente)
            .Include(u => u.Trabajador)
            .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        if (user is null)
        {
            logger.LogWarning("Credenciales invalidas del usuario");
            return Result.Failure<AuthResponseDto, DomainError>(AuthErrors.InvalidCredentials());
        }
        
        var roles = await userManager.GetRolesAsync(user);
        
        // Comprobamos que su ficha asociada siga activa (baja lógica)
        if ((roles.Contains(Roles.Cliente) &&
             (user.Cliente is null || !user.Cliente.IsActivo)) ||
            ((roles.Contains(Roles.Operario) ||
              roles.Contains(Roles.Mecanico) ||
              roles.Contains(Roles.Responsable)) &&
             (user.Trabajador is null || !user.Trabajador.IsActivo)))
        {
            logger.LogWarning("Intento de login de cuenta desactivada {UserId}", user.Id);
            return Result.Failure<AuthResponseDto, DomainError>(AuthErrors.InactiveAccount("La cuenta de usuario se encuentra desactivada"));
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Contraseña, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            logger.LogWarning("Contraseña incorrecta del usuario {UserId}", user.Id);
            logger.LogWarning("Restablcer contraseña en api/auth/login/contrasena");
            return Result.Failure<AuthResponseDto, DomainError>(AuthErrors.InvalidPassword());
        }

        var rolPrincipal = roles.FirstOrDefault() ?? Roles.Cliente;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        foreach (var rol in roles)
            claims.Add(new Claim(ClaimTypes.Role, rol));

        if (roles.Contains(Roles.Mecanico))
            claims.Add(new Claim("tipo_trabajo", "Mecanico"));

        if (roles.Contains(Roles.Operario))
            claims.Add(new Claim("tipo_trabajo", "Operario"));

        var key = Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]
                                         ?? throw new InvalidOperationException("JWT Secret no configurado"));

        var expiresAt = DateTime.UtcNow.AddMinutes(120);
        // var expiresAt = DateTime.UtcNow.AddMinutes(15);
        var tokenHandler = new JwtSecurityTokenHandler();

        var token = tokenHandler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = configuration["Jwt:Issuer"],
            Audience = configuration["Jwt:Audience"],
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        });

        var tokenString = tokenHandler.WriteToken(token);

        logger.LogInformation("Usuario {UserId} ha iniciado sesion", user.Id);

        var usuarioDto = new UsuarioResponseDto(
            Id: user.Id,
            Email: user.Email ?? string.Empty,
            Telefono: user.PhoneNumber ?? string.Empty,
            Rol: rolPrincipal,
            ClienteId: user.Cliente?.Id,
            TrabajadorId: user.Trabajador?.Id,
            CreatedAt: user.CreatedAt
        );

        return Result.Success<AuthResponseDto, DomainError>(new AuthResponseDto(tokenString, expiresAt, usuarioDto));
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<Result<string, DomainError>> RecuperarContrasena(RecuperarContrasenaDto request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var usuario = await userManager.FindByEmailAsync(email);
        // Comprobamos que existe el Email
        if (usuario is null)
        {
            logger.LogWarning("No existe este email {Email}", email);
            return Result.Failure<string, DomainError>(AuthErrors.EmailNotFound());
        }
        
        var user = await userManager.Users
            .AsNoTracking().Include(u => u.Cliente)
            .AsNoTracking().Include(u => u.Trabajador)
            .FirstOrDefaultAsync(u => u.Id == usuario.Id, cancellationToken);

        if(user is null)
        {
            logger.LogWarning("No existe este email {Email}", email);
            return Result.Failure<string, DomainError>(AuthErrors.EmailNotFound());
        }
        
        var nombreDestinatario = user?.Cliente?.Nombre
                                 ?? user?.Trabajador?.Nombre
                                 ?? user?.UserName
                                 ?? "Admin";
       
        
        //Cambiar contraseña a una aleatoria siguiendo los principios requeridos de esta
        // Al menos un número (0-9) - Al menos una minúscula (a-z) - Al menos una mayúscula (A-Z) - Al menos un carácter especial (!, ?, @, #...) - Mínimo de caracteres (8)
        var nuevaContra = NuevaContrasena();
        
        // token de para reemplazar el hash
        var token = await userManager.GeneratePasswordResetTokenAsync(usuario);
        // Reemplazomos su clave
        var nueva = await userManager.ResetPasswordAsync(usuario, token, nuevaContra);

        if (!nueva.Succeeded)
        {
            var errores = string.Join(", ", nueva.Errors.Select(e => e.Description));
            logger.LogWarning("No se pudo restablecer la contraseña para {Email}: {Errores}", email, errores);
            return Result.Failure<string, DomainError>(AuthErrors.ErrorServer("No se pudo restablecer la contraseña")); 
        }
        
        //Enviar correo electronico con la nueva contraseña del usuario
        await notificationEmail.EnviarAsync(new RecuperaContrasenaEmailDto(
            EmailDestino: email,
            NombreCliente: nombreDestinatario,
            ContraNueva: nuevaContra
        ), cancellationToken);
        
        logger.LogInformation("Contraseña cambiada del usuario {Email}", email);
        //Devolvemos texto con que infomre al usuario de que se ha enviado un email con nueva contraseña.
        return Result.Success<string, DomainError>("Se ha enviado a tu correo electronico la nueva contraseña");
    }


    /// <summary>
    /// Se obtiene la información del perfil propio
    /// </summary>
    /// <param name="principal">Es el contexto de la seguridad</param>
    /// <returns>Devuelve los datos del usuario</returns>
    public async Task<Result<UsuarioResponseDto, DomainError>> GetCurrentUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var userIdStr = principal.FindFirstValue(ClaimTypes.NameIdentifier) 
                        ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!long.TryParse(userIdStr, out var userId))
        {
            return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.UserNotFound());
        }
        
        // Primero vemos si esta en Cache
        var cached = await cache.GetTAsync<UsuarioResponseDto>(CacheKey(userId));
        if (cached is not null) {
            logger.LogDebug("Usuario {Id} obtenido de la caché", userId);
            return Result.Success<UsuarioResponseDto, DomainError>(cached);
        }

        //Si no esta consultamos BD
        var user = await userManager.Users
            .Include(u => u.Cliente)
            .Include(u => u.Trabajador)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            logger.LogWarning("Usuario {UserId} no encontrado", userId);
            return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.UserNotFound(userId));
        }

        var roles = await userManager.GetRolesAsync(user);
        var rolPrincipal = roles.FirstOrDefault() ?? Roles.Cliente;
        
        var usuarioDto = new UsuarioResponseDto(
            Id: user.Id,
            Email: user.Email ?? string.Empty,
            Telefono: user.PhoneNumber ?? string.Empty,
            Rol: rolPrincipal,
            ClienteId: user.Cliente?.Id,
            TrabajadorId: user.Trabajador?.Id,
            CreatedAt: user.CreatedAt
        );
        // Guardamos el Dto en caché
        await cache.SetAsync(CacheKey(userId), usuarioDto);
        logger.LogDebug("Usuario {UserId} guardado en caché", userId);
        return Result.Success<UsuarioResponseDto, DomainError>(usuarioDto);
    }


    public async Task<UnitResult<DomainError>> UpdatePasswordAsync(ClaimsPrincipal principal, UsuarioContrasenaDto dto,
        CancellationToken cancellationToken)
    {
        var userIdStr = principal.FindFirstValue(ClaimTypes.NameIdentifier) 
                        ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!long.TryParse(userIdStr, out var userId))
        {
            return UnitResult.Failure<DomainError>(AuthErrors.UserNotFound());
        }
        
        var user = await userManager.Users
            .Include(u => u.Cliente)
            .Include(u => u.Trabajador)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            logger.LogWarning("Usuario {UserId} no encontrado", userId);
            return UnitResult.Failure<DomainError>(AuthErrors.UserNotFound(userId));
        }
        
        //Cambiar contraseña siguiendo los principios requeridos de esta
        // Al menos un número (0-9) - Al menos una minúscula (a-z) - Al menos una mayúscula (A-Z) - Al menos un carácter especial (!, ?, @, #...) - Mínimo de caracteres (8)
        var validationResult = await validatorCambioPassAsync.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errores = string.Join(" | ", validationResult.Errors.Select(e => e.ErrorMessage));
            logger.LogWarning("Validación fallida en registro: {Errores}", errores);
            return Result.Failure<UsuarioResponseDto, DomainError>(AuthErrors.Validation(validationResult.ToDictionary()));
        }
        
        //Comprobamos si la contraseña antigua añadida coincide con la guardada 
        var esValida = await userManager.CheckPasswordAsync(user, dto.ContraseñaAntigua);

        if (!esValida)
        {
            var errores = new Dictionary<string, string[]>
            {
                [nameof(dto.ContraseñaAntigua)] = ["La contraseña antigua no coincide"]
            };
            return UnitResult.Failure<DomainError>(ValidationError.Passwords(errores));
        }
        
        // Comprobamos si la contraseña nueva coincidecon su confirmacón
        if (dto.ContrasenaNueva != dto.Confirmacion)
        {
            var errores = new Dictionary<string, string[]>
            {
                [nameof(dto.Confirmacion)] = ["La nueva contraseña y la confirmación no coinciden"]
            };
            return UnitResult.Failure<DomainError>(ValidationError.Passwords(errores));
        }
        
        // Actualizamos la contaseña y comprobamos si hay fallos con los errores de identity
        // Con esto el token se camnia solo
        var passActalizada = await userManager.ChangePasswordAsync(user, dto.ContraseñaAntigua, dto.ContrasenaNueva);
        if (!passActalizada.Succeeded)
        {
            var errores = new Dictionary<string, string[]>
            {
                [nameof(dto.ContrasenaNueva)] = passActalizada.Errors.Select(e => e.Description).ToArray()
            };
            return UnitResult.Failure<DomainError>(ValidationError.Passwords(errores));
        }
        
        logger.LogInformation("Contraseña actualizada del usuario {Id}", user.Id);
        //Devolvemos NoContent.
        return UnitResult.Success<DomainError>();
    }



    #region Metodos privados

    /// <summary>
    /// Generamos una nueva contraseña con los requisitos necesarios
    /// </summary>
    /// <returns>Nueva Contraseña</returns>
    private static string NuevaContrasena()
    {
        // Cambiar contraseña a una aleatoria
        // Al menos un número, una minúscula, una mayúscula,
        // un carácter especial y un mínimo de 8 caracteres.
        const string numeros = "0123456789";
        const string minusculas = "abcdefghijklmnopqrstuvwxyz";
        const string mayusculas = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string caracteres = "!@#$€%&?";
        const string todos = numeros + minusculas + mayusculas + caracteres;

        // Elige una longitud aleatoria entre 8 y 12 (el 13 no se incluye)
        var longitud = RandomNumberGenerator.GetInt32(8, 13);

        var c = new char[longitud];

        // 1 de cada tipo obligatorio
        c[0] = numeros[RandomNumberGenerator.GetInt32(numeros.Length)];
        c[1] = minusculas[RandomNumberGenerator.GetInt32(minusculas.Length)];
        c[2] = mayusculas[RandomNumberGenerator.GetInt32(mayusculas.Length)];
        c[3] = caracteres[RandomNumberGenerator.GetInt32(caracteres.Length)];

        // Rellena el resto hasta la longitud elegida
        for (var i = 4; i < longitud; i++)
        {
            c[i] = todos[RandomNumberGenerator.GetInt32(todos.Length)];
        }

        // Mezcla los caracteres
        RandomNumberGenerator.Shuffle(c);

        var nuevaContra = new string(c);
        return nuevaContra;//Ejemplo: R5!pL3&n --> Contraseña segura
    }

    #endregion
    
}