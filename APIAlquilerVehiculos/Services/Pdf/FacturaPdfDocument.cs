using APIAlquilerVehiculos.Models.Reservas;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

public class FacturaPdfDocument : IDocument
{
    private readonly Reserva _reserva;

    public FacturaPdfDocument(Reserva reserva)
    {
        _reserva = reserva;
    }

    public DocumentMetadata GetMetadata()
        => DocumentMetadata.Default;

    public DocumentSettings GetSettings()
        => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);

            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Column(column =>
            {
                column.Item()
                    .Text("FACTURA")
                    .FontSize(24)
                    .Bold();

                column.Item()
                    .Text($"Referencia: {_reserva.CodigoRefencia}");

                column.Item()
                    .Text($"Fecha de emisión: {DateTime.Now:dd/MM/yyyy}");

                column.Item()
                    .PaddingVertical(10)
                    .LineHorizontal(1);
            });

            page.Content().Column(column =>
            {
                column.Spacing(10);

                // Información de la reserva
                column.Item().Text("Datos del alquiler").Bold();

                column.Item().Text(
                    $"Fecha de recogida: {_reserva.FechaRecogida:dd/MM/yyyy}");

                column.Item().Text(
                    $"Fecha de devolución: {_reserva.FechaDevolucion:dd/MM/yyyy}");

                column.Item().Text(
                    $"Duración: {_reserva.CalcularDiasAlquiler()} días");

                // Líneas de reserva
                column.Item()
                    .PaddingTop(15)
                    .Text("Conceptos facturados")
                    .Bold();

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(4);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Concepto").Bold();
                        header.Cell().Text("Cantidad").Bold();
                        header.Cell().Text("Precio unitario").Bold();
                        header.Cell().Text("Subtotal").Bold();
                    });

                    foreach (LineaReserva linea in _reserva.Lineas)
                    {
                        table.Cell().Text(linea.Concepto);
                        table.Cell().Text(linea.Cantidad.ToString());

                        table.Cell().Text(
                            $"{linea.PrecioUnitario:N2} €");

                        table.Cell().Text(
                            $"{linea.Subtotal:N2} €");
                    }
                });

                // Total
                column.Item()
                    .PaddingTop(20)
                    .AlignRight()
                    .Text($"TOTAL: {_reserva.PrecioTotal:N2} €")
                    .FontSize(16)
                    .Bold();
            });

            page.Footer()
                .AlignCenter()
                .Text($"Reserva: {_reserva.CodigoRefencia}");
        });
    }
}