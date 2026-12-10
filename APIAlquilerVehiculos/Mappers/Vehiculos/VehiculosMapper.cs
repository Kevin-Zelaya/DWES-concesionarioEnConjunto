using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;


namespace APIAlquilerVehiculos.Mappers.Vehiculos;

/// <summary>
/// Contiene los metodos de conversion entre entidades de vehiculos y sus DTO.
/// </summary>
public static class VehiculoMapper
{
    /// <summary>
    /// Convierte un vehículo en el DTO utilizado para mostrarlo en el catálogo.
    /// Incluye el precio calculado para unas fechas concretas y la valoracion media.
    /// </summary>
    /// <param name="vehiculo">Vehiculo que se va a convertir.</param>
    /// <param name="precioSegunFechas">Precio de alquiler calculado según las fechas solicitadas.</param>
    /// <param name="valoracionMedia">Valoracion media del vehículo.</param>
    /// <returns>DTO del vehículo preparado para el catálogo.</returns>
    public static VehiculoCatalogoResponseDto ToCatalogoResponseDto(this Vehiculo vehiculo, decimal precioSegunFechas, decimal valoracionMedia)
    {
        return new VehiculoCatalogoResponseDto
        {
            Matricula = vehiculo.Matricula,
            valoracion = valoracionMedia,
            MarcaId = vehiculo.MarcaId,
            Marca = vehiculo.Marca?.Nombre ?? string.Empty,
            Modelo = vehiculo.Modelo,
            Acriss = vehiculo.Acriss,
            Categoria = vehiculo.categoria,
            ConcesionarioId = vehiculo.Concesionario_id,
            Color = vehiculo.Color,
            Combustible = vehiculo.Combustible,
            Maletero = vehiculo.Maletero,
            NumeroPlazas = vehiculo.NumeroPlazas,
            Autonomia = vehiculo.Autonomia,
            Imagenes = vehiculo.AlbumId,
            Estado = vehiculo.Estado,
            PrecioDeAlquilerSegunfechas = precioSegunFechas,
            Fotos = vehiculo.Album.Imagenes
        };
    }

    /// <summary>
    /// Convierte un vehiculo en el DTO completo utilizado para las respuestas de la API.
    /// </summary>
    /// <param name="vehiculo">Vehiculo que se va a convertir.</param>
    /// <returns>DTO con los datos de respuesta asociados al vehículo.</returns>
    public static VehiculoResponseDto ToResponseDto(this Vehiculo vehiculo)
    {
        return new VehiculoResponseDto
        {
            Id = vehiculo.Id,
            Matricula = vehiculo.Matricula,
            MarcaId = vehiculo.MarcaId,
            Marca = vehiculo.Marca?.Nombre ?? string.Empty,
            Modelo = vehiculo.Modelo,
            Acriss = vehiculo.Acriss,
            Categoria = vehiculo.categoria,
            ConcesionarioId = vehiculo.Concesionario_id,
            Color = vehiculo.Color,
            Combustible = vehiculo.Combustible,
            Maletero = vehiculo.Maletero,
            NumeroPlazas = vehiculo.NumeroPlazas,
            Autonomia = vehiculo.Autonomia,
            Imagenes = vehiculo.AlbumId,
            Estado = vehiculo.Estado,
            PrecioPorDia = vehiculo.precioPorDia,
            UltimaRevision = vehiculo.UltimaRevision,
            Activo = vehiculo.Activo,
            CreatedAt = vehiculo.CreatedAt,
            UpdatedAt = vehiculo.UpdatedAt,
            Fotos = vehiculo.Album.Imagenes
        };
    }

    /// <summary>
    /// Convierte un DTO de creacion en una entidad Vehículo.
    /// </summary>
    /// <param name="dto">Datos introducidos para crear el vehículo.</param>
    /// <returns>Entidad Vehículo creada a partir del DTO.</returns>
    public static Vehiculo ToVehiculo(this VehiculoCreateDto dto)
    {
        return new Vehiculo
        {
            Matricula = dto.Matricula,
            MarcaId = dto.MarcaId,
            Modelo = dto.Modelo,
            Acriss = dto.Acriss,
            categoria = dto.Categoria,
            Concesionario_id = dto.ConcesionarioId,
            Color = dto.Color,
            Combustible = dto.Combustible,
            Maletero = dto.Maletero,
            NumeroPlazas = dto.NumeroPlazas,
            Autonomia = dto.Autonomia,
            Estado = dto.Estado,
            precioPorDia = (decimal)dto.PrecioPorDia,
            UltimaRevision = dto.UltimaRevision,
            Activo = dto.Activo
        };
    }

    /// <summary>
    /// Convierte un DTO de actualizacion en una entidad Vehiculo.
    /// Los valores opcionales se convierten a sus tipos definidos despues de validar su presencia.
    /// </summary>
    /// <param name="dto">Datos introducidos para actualizar el vehiculo.</param>
    /// <returns>Entidad Vehiculo creada a partir de los datos de actualizacion.</returns>
    public static Vehiculo ToVehiculo(this VehiculoUpdateDto dto)
    {
        return  new Vehiculo()
        {
            Matricula = (string)dto.Matricula!,
            MarcaId = (int)dto.MarcaId!,
            Modelo = (string)dto.Modelo!,
            Acriss = (string)dto.Acriss!,
            categoria = (CategoriaEnum)dto.Categoria!,
            Concesionario_id = (int)dto.ConcesionarioId!,
            Color = dto.Color!,
            Combustible = (CombustibleEnum)dto.Combustible!,
            Maletero = (double)dto.Maletero!,
            NumeroPlazas = (int)dto.NumeroPlazas!,
            Autonomia = (double)dto.Autonomia!,
            AlbumId = (long)dto.Imagenes!,
            Estado = (EstadoEnum)dto.Estado!,
            precioPorDia = (decimal)dto.PrecioPorDia!,
            UltimaRevision = (DateTime)dto.UltimaRevision!,
            Activo = (bool)dto.Activo!
        };
        
    }
}