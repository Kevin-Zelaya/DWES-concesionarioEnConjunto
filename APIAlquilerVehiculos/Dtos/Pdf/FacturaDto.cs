public class FacturaDto
{
    public string NumeroFactura { get; set; } = string.Empty;
    public string CodigoReserva { get; set; } = string.Empty;

    public DateTime FechaEmision { get; set; }

    // Cliente
    public string NombreCliente { get; set; } = string.Empty;
    public string DocumentoCliente { get; set; } = string.Empty;
    public string EmailCliente { get; set; } = string.Empty;

    // Empresa
    public string NombreEmpresa { get; set; } = string.Empty;
    public string NifEmpresa { get; set; } = string.Empty;
    public string DireccionEmpresa { get; set; } = string.Empty;

    public List<LineaReserva> Lineas { get; set; } = [];

    public decimal BaseImponible { get; set; }
    public decimal PorcentajeIva { get; set; }
    public decimal ImporteIva { get; set; }
    public decimal Total { get; set; }

    public bool EstaPagada { get; set; }
}