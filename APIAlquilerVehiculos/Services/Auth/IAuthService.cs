using System.Security.Claims;
using APIAlquilerVehiculos.Dtos.Auth;
using APIAlquilerVehiculos.Errors.Common;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Mvc;

namespace APIAlquilerVehiculos.Services;

public interface IAuthService
{
    /// <summary>
    /// Registra un nuevo cliente guardando el registro y creando el nuevo usuario Cliente 
    /// </summary>
    /// <param name="request">DTO de petición datos y contraseña del cliente.</param>
    /// /// <param name="cancellationToken">Token para cancelar la operación asíncrona</param>
    /// <returns>Devuelve los datos del cliente sin la contraseña</returns>
    Task<Result<UsuarioResponseDto, DomainError>> SignupAsync(SignupDto request, CancellationToken cancellationToken);
    
    /// <summary>
    /// Autentica a un usuario con su correo electrónico y contraseña, verificando (ya sea usuario o trabajador) no haya sido dada de baja lógica.
    /// </summary>
    /// <param name="request">Email y contrasseña de usuario</param>
    /// /// <param name="cancellationToken">Token para cancelar la operación asíncrona</param>
    /// <returns>
    /// Devuelve un token y su fecha de expicción, ademas de datos del usuario.
    /// Si no da errores 
    /// </returns>
    Task<Result<AuthResponseDto, DomainError>> LoginAsync(LoginDto request, CancellationToken cancellationToken);
    
    /// <summary>
    /// Autentica a un usuario con su correo electrónico y contraseña, verificando (ya sea usuario o trabajador) no haya sido dada de baja lógica.
    /// </summary>
    /// <param name="request">Email del usuario</param>
    /// /// <param name="cancellationToken">Token para cancelar la operación asíncrona</param>
    /// <returns>
    /// Devuelve un token y su fecha de expicción, ademas de datos del usuario.
    /// Si no da errores 
    /// </returns>
    Task<Result<string, DomainError>> RecuperarContrasena(RecuperarContrasenaDto request, CancellationToken cancellationToken);
    
    /// <summary>
    /// Se accede a la información unicamente del usuario
    /// </summary>
    /// <param name="principal">Se accede al propio usuario</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona</param>
    /// <returns>Devuelve los datos de usuario</returns>
    Task<Result<UsuarioResponseDto, DomainError>> GetCurrentUserAsync(ClaimsPrincipal principal, CancellationToken cancellationToken);
    
    /// <summary>
    /// Cabiar la contraseña del usuario
    /// </summary>
    /// <param name="principal">Se accede al propio usuario</param>
    /// <param name="dto">Contrseña antigua, nueva y su confirmación</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona</param>
    /// <returns>Devuelve n NoConten si e correcto</returns>
    Task<UnitResult<DomainError>> UpdatePasswordAsync(ClaimsPrincipal principal, UsuarioContrasenaDto dto, CancellationToken cancellationToken);

    
}