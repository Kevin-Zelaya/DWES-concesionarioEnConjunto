using APIAlquilerVehiculos.Models.Reservas;

public interface IFacturaService
{
    byte[] GenerarFacturaPdf(Reserva reserva);
}