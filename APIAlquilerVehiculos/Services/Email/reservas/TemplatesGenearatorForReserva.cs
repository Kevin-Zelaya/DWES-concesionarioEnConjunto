using APIAlquilerVehiculos.Services.Email;

public static class TemplatesGeneratorForReserva
{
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
}