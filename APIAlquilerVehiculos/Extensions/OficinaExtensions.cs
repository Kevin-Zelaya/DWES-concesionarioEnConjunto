using System.Globalization;
using System.Runtime.InteropServices;
using APIAlquilerVehiculos.Models;

namespace APIAlquilerVehiculos.Extensions;

public static class OficinaExtensions
{
    private static readonly TimeZoneInfo ZonaHorariaMadrid =
        TimeZoneInfo.FindSystemTimeZoneById(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? "Romance Standard Time"
                : "Europe/Madrid");

    /// <summary>
    /// Comprueba si una fecha UTC está dentro del horario de recogida de la oficina.
    /// La oficina permanece cerrada los sábados y domingos.
    /// Se permite recoger el vehículo hasta una hora antes del cierre.
    /// </summary>
    public static bool EstaDentroDelHorario(
        this Oficina oficina,
        DateTime fechaUtc)
    {
        if (string.IsNullOrWhiteSpace(oficina.Horario))
            return false;

        // Convertimos la fecha UTC a la hora local de Madrid.
        var fechaLocal = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc),
            ZonaHorariaMadrid);

        // Comprobamos si es fin de semana.
        if (fechaLocal.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return false;

        // Separamos la hora de apertura y cierre.
        var horas = oficina.Horario.Split('-');

        if (horas.Length != 2)
            return false;

        // Interpretamos las horas independientemente de la cultura del servidor.
        if (!TimeOnly.TryParse(
                horas[0].Trim(),
                CultureInfo.InvariantCulture,
                out var apertura) ||
            !TimeOnly.TryParse(
                horas[1].Trim(),
                CultureInfo.InvariantCulture,
                out var cierre))
        {
            return false;
        }

        // Obtenemos la hora local que queremos comprobar.
        var hora = TimeOnly.FromDateTime(fechaLocal);

        // Se permite recoger hasta una hora antes del cierre.
        return hora >= apertura && hora <= cierre.AddHours(-1);
    }
}