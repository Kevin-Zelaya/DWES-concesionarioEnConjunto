using APIAlquilerVehiculos.Errors.Common;

namespace APIAlquilerVehiculos.Errors.Pagos;

public static class PagoErrors
{
    public static NotFoundError ReservaNotFound(long reservaId)
        => NotFoundError.FromResource("Reserva", reservaId.ToString());

    public static BusinessRuleError ImporteInvalido()
        => new("El importe debe ser mayor que cero.");

    public static BusinessRuleError TipoOperacionInvalido()
        => new("El tipo de operación de pago no es válido.");

    public static BusinessRuleError NoHayPagosPendientes()
        => new("La reserva no tiene pagos pendientes.");

    public static BusinessRuleError ReservaNoPendiente()
        => new("La reserva no se encuentra en estado pendiente.");

    public static InternalError ErrorProcesarPago()
        => InternalError.ErrorServer("Se ha producido un error al procesar el pago.");
}