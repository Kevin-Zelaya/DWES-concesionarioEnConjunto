using System.Text;
using APIAlquilerVehiculos.Services.Email;

public static class TemplatesGeneratorForReserva
{
    /// <summary>
    /// Genera el contenido HTML para la notificación de reserva confirmada
    /// </summary>
    /// <param name="emailTemplates"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
    public static string NotificacionReserva(this EmailTemplates emailTemplates, ReservaNotificationDto dto)
    {
        var html = $@"
            <html>
                <body>
                    <h1>Confirmación de Reserva</h1>
                    <p>Estimado/a {dto.NombreCliente},</p>
                    <p>Su reserva con código <strong>{dto.CodigoReserva}</strong> ha sido confirmada.</p>
                    <ul>
                        <li>Vehículo: {dto.Vehiculo}</li>
                        <li>Fecha de Recogida: {dto.FechaRecogida:dd/MM/yyyy HH:mm}</li>
                        <li>Fecha de Devolución: {dto.FechaDevolucion:dd/MM/yyyy HH:mm}</li>
                        <li>Precio Total: {dto.PrecioTotal:C}</li>
                    </ul>
                    <p>Gracias por elegirnos.</p>
                </body>
            </html>";

        return emailTemplates.CreateBase("Reserva confirmada", html);
    }
    /// <summary>
    /// Genera el contenido HTML para la notificación de cambio de estado de la reserva
    /// </summary>
    /// <param name="emailTemplates"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
    public static string NotificacionReservaEstado(this EmailTemplates emailTemplates, ReservaEstadoNotificationDto dto)
    {
        var html = $@"
            <html>
                <body>
                    <h1>{dto.Titulo}</h1>
                    <p>Estimado/a {dto.NombreCliente},</p>
                    <p>{dto.MensajeEstado}</p>
                    <p>{dto.Mensaje}</p>
                </body>
            </html>";

        return emailTemplates.CreateBase($"Actualización de tu reserva {dto.CodigoReserva}", html);
    }
    /// <summary>
    /// Genera el contenido HTML para la notificación de actualización de la reserva
    /// </summary>
    /// <param name="emailTemplates"></param>
    /// <param name="dto"></param>
    /// <returns></returns>
    public static string NotificacionReservaUpdated(
    this EmailTemplates emailTemplates,
        ReservaUpdatedNotificationDto dto)
    {
        var detalles = new StringBuilder();

        if (dto.DetallesActualizacion is not null)
        {
            detalles.Append("<ul>");

            foreach (var propiedad in dto.DetallesActualizacion.GetType().GetProperties())
            {
                var valor = propiedad.GetValue(dto.DetallesActualizacion);
                detalles.Append($"""
                    <li>
                        <strong>{propiedad.Name}:</strong> {valor}
                    </li>
                    """);
            }
            detalles.Append("</ul>");
        }
        else
        {
            detalles.Append("<p>No hay detalles adicionales.</p>");
        }
        var html = $"""
            <html>
                <body>
                    <h1>{dto.Titulo}</h1>
                    <p>Estimado/a {dto.NombreCliente},</p>
                    <p>{dto.MensajeEstado}</p>
                    <p>{dto.Mensaje}</p>
                    <strong>Detalles de la actualización:</strong>
                    {detalles}
                </body>
            </html>
            """;
        return emailTemplates.CreateBase($"Actualización de tu reserva {dto.CodigoReserva}", html);
    }
}