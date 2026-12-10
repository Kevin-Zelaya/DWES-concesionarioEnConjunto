using APIAlquilerVehiculos.Models.Usuarios;

namespace APIAlquilerVehiculos.Extensions;

public static class ClienteExtensions
{
    /// <summary>
    /// Calcula la edad actual del cliente teniendo en cuenta su fecha de nacimiento.
    /// </summary>
    /// <param name="cliente">Cliente cuya edad se desea calcular.</param>
    /// <returns>Edad actual del cliente en años.</returns>
    public static int CalcularEdad(this Cliente cliente)
    {
        return cliente.CalcularEdadEnFecha(DateTime.Today);
    }

    /// <summary>
    /// Calcula la edad del cliente en una fecha concreta.
    /// Se usa para reglas como RF-13: la edad se evalúa el día de la recogida.
    /// </summary>
    /// <param name="cliente">Cliente cuya edad se desea calcular.</param>
    /// <param name="fecha">Fecha en la que se evalúa la edad.</param>
    /// <returns>Edad del cliente en años en la fecha indicada.</returns>
    public static int CalcularEdadEnFecha(this Cliente cliente, DateTime fecha)
    {
        var referencia = DateOnly.FromDateTime(fecha);
        var nacimiento = DateOnly.FromDateTime(cliente.FechaNacimiento);

        // Calculamos la diferencia de años
        var edad = referencia.Year - nacimiento.Year;

        // Comprobamos si todavía no ha cumplido años en la fecha de referencia
        if (referencia < nacimiento.AddYears(edad))
            edad--;

        return edad;
    }

    /// <summary>
    /// Comprueba si el cliente tiene al menos 18 años.
    /// </summary>
    /// <param name="cliente">Cliente cuya mayoría de edad se desea comprobar.</param>
    /// <returns>True si tiene 18 años o más; false en caso contrario.</returns>
    public static bool EsMayorDeEdad(this Cliente cliente)
    {
        return cliente.CalcularEdad() >= 18;
    }

    /// <summary>
    /// Comprueba si el cliente tiene al menos 18 años en una fecha concreta.
    /// </summary>
    /// <param name="cliente">Cliente cuya mayoría de edad se desea comprobar.</param>
    /// <param name="fecha">Fecha en la que se evalúa la mayoría de edad.</param>
    /// <returns>True si tiene 18 años o más en esa fecha; false en caso contrario.</returns>
    public static bool EsMayorDeEdadEnFecha(this Cliente cliente, DateTime fecha)
    {
        return cliente.CalcularEdadEnFecha(fecha) >= 18;
    }
}