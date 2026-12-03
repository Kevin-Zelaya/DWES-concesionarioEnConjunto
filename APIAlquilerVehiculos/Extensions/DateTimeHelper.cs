public static class DateTimeHelper
{
    private static readonly TimeZoneInfo ZonaMadrid =
        TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows()
                ? "Romance Standard Time"
                : "Europe/Madrid");

    public static DateTime ConvertirAUtc(DateTime fecha)
    {
        return fecha.Kind switch
        {
            DateTimeKind.Utc => fecha,
            DateTimeKind.Local => fecha.ToUniversalTime(),
            DateTimeKind.Unspecified => TimeZoneInfo.ConvertTimeToUtc(
                fecha,
                ZonaMadrid),
            _ => throw new ArgumentOutOfRangeException(nameof(fecha))
        };
    }
}