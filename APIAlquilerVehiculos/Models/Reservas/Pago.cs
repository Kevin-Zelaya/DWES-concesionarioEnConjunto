
using System.Text.Json.Serialization;
using APIAlquilerVehiculos.Models.Reservas;

/// <summary>
/// Representa un intento de pago asociado a una reserva.
/// </summary>
public class Pago
{
    /// <summary>
    /// Identificador único del pago.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Identificador de la reserva asociada.
    /// </summary>
    public long ReservaId { get; set; }

    /// <summary>
    /// Reserva a la que pertenece el pago.
    /// </summary>
    [JsonIgnore]
    public Reserva Reserva { get; set; } = null!;

    /// <summary>
    /// Cantidad total que se ha intentado cobrar o se ha cobrado.
    /// </summary>
    public decimal Importe { get; set; }

    /// <summary>
    /// Identificador del pago original al que corresponde una devolución.
    /// </summary>
    public long? PagoOriginalId { get; set; }
    /// <summary>
    /// Divisa utilizada en el pago. Por defecto, euros.
    /// </summary>
    public string Divisa { get; set; } = "EUR";

    /// <summary>
    /// Estado actual del pago.
    /// </summary>
    public EstadoPago Estado { get; set; }
    /// <summary>
    /// Tipo de pago y en que momneto se hace
    /// </summary>
    public TipoOperacionPago TipoOperacion { get; set; }

    /// <summary>
    /// Marca de la tarjeta utilizada para realizar el pago.
    /// </summary>
    public MarcaTarjeta? MarcaTarjeta { get; set; }

    /// <summary>
    /// Fecha en la que se realizó el intento de pago.
    /// </summary>
    public DateTime Fecha { get; set; }

    /// <summary>
    /// Últimos cuatro dígitos de la tarjeta.
    /// </summary>
    public string? UltimosCuatroDigitos { get; set; } = string.Empty;

    /// <summary>
    /// Número de tarjeta cifrado.
    /// Nunca se almacena en texto plano.
    /// </summary>
    public string? TarjetaCifrada { get; set; } = string.Empty;

    /// <summary>
    /// Referencia devuelta por la pasarela de pago.
    /// </summary>
    public string? ReferenciaPasarela { get; set; } = string.Empty;
}


// Estados posibles de un pago.
public enum EstadoPago
{
    Pendiente,
    Procesando,
    Completado,
    Fallido,
    Cancelado,
    Reembolsado,
    ParcialmenteReembolsado
}

// Marcas de tarjeta admitidas.
public enum MarcaTarjeta
{
    // Tarjeta Visa.
    Visa,
    // Tarjeta Mastercard.
    Mastercard,
    // Cualquier otra marca de tarjeta.
    Otra
}


public enum TipoOperacionPago
{
    PagoInicial,
    PagoAdicional,
    DevolucionParcial,
    DevolucionTotal,
    PagoTardio,
}