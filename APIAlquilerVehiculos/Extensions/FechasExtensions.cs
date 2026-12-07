/// <summary>
/// Permite comprobar la diferencia horaria entre dos fechas agregando
/// horas extras a la fecha de recoigida para poder validar
/// </summary>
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
}