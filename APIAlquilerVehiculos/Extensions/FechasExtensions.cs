using System.Runtime.InteropServices;

public static class FechasExtensios
{
    public static bool FechasValidas(
        this DateTime fechaRecogida,
        DateTime fechaDevolucion,
        int diferenciaEnHoras)
    {
        return fechaDevolucion >= fechaRecogida.AddHours(diferenciaEnHoras);
    }
    
    public static bool FechaMayorQueHoy(this DateTime fecha)
    {
        return fecha>= DateTime.Now;
    }
    
    public static bool FechaMayorOIgualQueRecogida(this DateTime fechaRecogida, DateTime? fechaDevolucion)
    {
        return fechaDevolucion == null || fechaDevolucion >= fechaRecogida;
    }

    public static int DiferenciaEntreFechas(this DateTime fechaRecogida, DateTime? fechaDevolucion)
    {
        return fechaDevolucion == null ? 30 : (fechaDevolucion.Value - fechaRecogida).Days;
    }

    private static readonly TimeZoneInfo ZonaHorariaMadrid =
        TimeZoneInfo.FindSystemTimeZoneById(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? "Romance Standard Time"
                : "Europe/Madrid");

    public static DateTime ConvertirMadridAUtc(this DateTime fecha)
    {
        var fechaLocal = DateTime.SpecifyKind(
            fecha,
            DateTimeKind.Unspecified);

        if (ZonaHorariaMadrid.IsInvalidTime(fechaLocal))
            throw new ArgumentException("La hora indicada no existe en Madrid.");

        if (ZonaHorariaMadrid.IsAmbiguousTime(fechaLocal))
            throw new ArgumentException("La hora indicada es ambigua en Madrid.");

        return TimeZoneInfo.ConvertTimeToUtc(
            fechaLocal,
            ZonaHorariaMadrid);
    }

    public static DateTime ConvertirUtcAMadrid(this DateTime fechaUtc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc),
            ZonaHorariaMadrid);
    }
}