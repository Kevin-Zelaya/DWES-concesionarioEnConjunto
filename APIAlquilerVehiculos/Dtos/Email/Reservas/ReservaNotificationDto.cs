using APIAlquilerVehiculos.Dtos.Email;

/// <summary>
/// Notificación estandar para confirmar una reserva
/// </summary>
public record ReservaNotificationDto(
    string EmailDestino,
    string NombreCliente,
    string CodigoReserva,
    string Vehiculo,
    DateTime FechaRecogida,
    DateTime FechaDevolucion,
    decimal PrecioTotal
) : IEmailNotificacionDto
{
    public string Asunto => $"Reserva de vehículo {CodigoReserva}";
};

public record ReservaEstadoNotificationDto(
    string EmailDestino,
    string NombreCliente,
    string CodigoReserva,
    string Titulo,
    string MensajeEstado,
    string Mensaje,
    TipoAvisoEmail TipoAviso
) : IEmailNotificacionDto
{
    public string Asunto => $"Actualización de tu reserva {CodigoReserva}";
};
public record ReservaUpdatedNotificationDto(
    string EmailDestino,
    string NombreCliente,
    string CodigoReserva,
    string Titulo,
    string MensajeEstado,
    string Mensaje,
    TipoAvisoEmail TipoAviso,
    object? DetallesActualizacion
) : IEmailNotificacionDto
{
    public string Asunto => $"Actualización de tu reserva {CodigoReserva}";
};
