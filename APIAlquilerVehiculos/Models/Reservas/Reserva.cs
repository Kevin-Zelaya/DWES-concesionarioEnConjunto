using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Usuarios;

namespace APIAlquilerVehiculos.Models.Reservas;

/// <summary>
/// Cabecera reserva, relación en base 
/// lineas reserva, en la que una reserva
/// tiene muchas lineas de reservas.
/// Precio total se calcula en base a las lineas
/// </summary>
public class Reserva
{
    public long Id {get; set;}
    public string? CodigoRefencia {get; set;}
    public long ClienteId {get; set;}
    public Cliente? Cliente {get; set;} 
    // Trabajador que lo crea
    public long? TrabajadorId {get; set;}
    public CategoriaEnum Categoria {get; set;}
    public string? VehiculoId {get; set;}
    public Vehiculo? Vehiculo {get; set;}
    public DateTime FechaCreacion {get; set;}
    public DateTime FechaRecogida {get; set;}
    public DateTime FechaDevolucion {get; set;}
    public Estado Estado {get; set;}
    public List<LineaReserva> Lineas {get; set;} = [];
    public decimal PrecioTotal { get; set; }
    public DateTime? FechaExpiracionPago { get; set; }
    public List<Pago> Pagos { get; set; } = [];
    public string? Notas {get; set;}
    // control de concurrencia
    public uint RowVersion {get; set;}
    public int CalcularDiasAlquiler()
    {
        return (FechaDevolucion.Date - FechaRecogida.Date).Days;
    }
    public static int CalcularDiasAlquiler(
        DateTime FechaRecogida,
        DateTime FechaDevolución
    )
    {
        return (FechaDevolución.Date - FechaRecogida.Date).Days;
    }
}
/// <summary>
/// Posibles estados de una reserva
/// enum de posibilidades.
/// </summary>
public enum Estado
{
    Pendiente,
    Confirmada,
    EnCurso,
    Finalizada,
    Caducada,
    Cancelada,
    NoPresentado,
    Modificada // permite controlar un reenvio de factura y notificación
}