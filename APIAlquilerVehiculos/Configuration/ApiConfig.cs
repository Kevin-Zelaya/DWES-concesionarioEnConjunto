namespace APIAlquilerVehiculos.Configuration;

/// <summary>
/// Configuración de la API
/// </summary>
public class ApiConfig
{
    /// <summary>
    /// Nombre de la sección de appsettings de la que se leen estos valores.
    /// </summary>
    public const string SectionName = "Api";

    public string Nombre { get; set; } = "Productos EF Core API";
    public string Mensaje { get; set; } = "CRUD con Entity Framework Core + PostgreSQL";
    public bool shouldRecreateDb {get; set;} = false;
}