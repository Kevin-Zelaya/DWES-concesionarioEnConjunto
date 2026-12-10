using APIAlquilerVehiculos.Models.Reservas;
using QuestPDF.Fluent;

public class FacturaService : IFacturaService
{
    private readonly ILogger<FacturaService> _logger;

    public FacturaService(ILogger<FacturaService> logger)
    {
        _logger = logger;
    }

    public byte[] GenerarFacturaPdf(Reserva reserva)
    {
        ArgumentNullException.ThrowIfNull(reserva);

        try
        {
            var document = new FacturaPdfDocument(reserva);

            var pdf = document.GeneratePdf();

            _logger.LogInformation(
                "Factura generada para la reserva {ReservaId}",
                reserva.Id);

            return pdf;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error generando la factura de la reserva {ReservaId}",
                reserva.Id);

            throw;
        }
    }
}