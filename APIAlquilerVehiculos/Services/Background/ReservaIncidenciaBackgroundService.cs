using System.Diagnostics.CodeAnalysis;
using APIAlquilerVehiculos.Dtos.Email;
using APIAlquilerVehiculos.Services.Email;
using Serilog;

[ExcludeFromCodeCoverage]
public class ReservaIncidenciaBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ReservaIncidenciaBackgroundService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct = default)
    {
        while (!ct.IsCancellationRequested)
        {
            Log.Information("[BACKGROUND-INCIDENCIAS] Iniciando comprobación de incidencias pendientes de notificar.");

            try
            {
                using var scope = scopeFactory.CreateScope();

                var incidenciaService = scope.ServiceProvider
                    .GetRequiredService<IncidenciaService>();

                var notificationService = scope.ServiceProvider
                    .GetRequiredService<INotificationService>();

                var emailService = scope.ServiceProvider
                    .GetRequiredService<INotificationEmailService>();

                // Obtener todas las incidencias registradas.
                var incidencias = incidenciaService.GetAll();

                foreach (var incidencia in incidencias)
                {
                    ct.ThrowIfCancellationRequested();

                    var toNotificate = incidencia.Value;

                    // Comprobar si ya se ha notificado en las últimas 24 horas.
                    if (toNotificate.FechaUltimaNotificacion.HasValue &&
                        toNotificate.FechaUltimaNotificacion.Value > DateTime.UtcNow.AddHours(-24))
                        continue;

                    // Se notifica por SignalR.
                    await notificationService.NotifyUserAsync(
                        toNotificate.ClienteId.ToString(),
                        new ResourceNotification<string>
                        {
                            Resource = "Reserva",
                            Action = "Incidencia",
                            ResourceId = toNotificate.CodigoReferencia,
                            Message = toNotificate.Descripcion,
                            Data = new
                            {
                                toNotificate.CodigoReferencia
                            },
                            CreatedAt = toNotificate.FechaDeteccion
                        });

                    // Notificar por correo 
                    await emailService.EnviarAsync(new ReservaEstadoNotificationDto(
                        toNotificate.Email,
                        toNotificate.Nombre,
                        toNotificate.CodigoReferencia,
                        "Incidencia en su reserva",
                        toNotificate.Tipo == TipoIncidencia.DevolucionTardia
                            ? "No ha realizado la devolución del vehículo a la hora prevista"
                            : "El vehículo que se le ha asignado aún no ha sido devuelto por otro usuario",
                        toNotificate.Descripcion,
                        TipoAvisoEmail.Peligro
                    ));

                    // Actualizar la fecha de la última notificación.
                    toNotificate = toNotificate with
                    {
                        FechaUltimaNotificacion = DateTime.UtcNow
                    };

                    // Actualizar la incidencia en memoria.
                    incidenciaService.Update(incidencia.Key, toNotificate);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error al procesar las incidencias automáticamente.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), ct);
        }
    }
}
