namespace APIAlquilerVehiculos.Services.Vehiculo;

/// <summary>
/// Claves de los vehículos en la caché. Las comparten el controlador, que lee y guarda,
/// y el servicio, que actualiza y borra.
/// </summary>
public static class VehiculoCacheKeys
{
    /// <summary>
    /// Tiempo que se guardan los datos. Ojo: las reservas, los partes y las marcas
    /// también cambian vehículos sin pasar por VehiculoService, y esos cambios tardan en verse hasta este tiempo.
    /// </summary>
    public static readonly TimeSpan Duracion = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Guarda la versión actual de los listados. Al borrarla, todas las páginas guardadas
    /// dejan de usarse, sin tener que buscarlas una a una.
    /// </summary>
    public const string Version = "vehiculos:version";

    /// <summary>
    /// Clave de un vehículo.
    /// </summary>
    public static string PorId(string id) => $"vehiculo:{id}";

    /// <summary>
    /// Clave de una página del listado.
    /// </summary>
    public static string Pagina(string version, int currentPage, int pageSize) =>
        $"vehiculos:{version}:{currentPage}:{pageSize}";
}
