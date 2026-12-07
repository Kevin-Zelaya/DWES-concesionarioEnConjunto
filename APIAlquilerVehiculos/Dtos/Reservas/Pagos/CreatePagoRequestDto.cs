
using System.ComponentModel.DataAnnotations;

namespace APIAlquilerVehiculos.DTOs.Pagos;


public class ProcesarPagoRequestDto
{
    public string NumeroTarjeta { get; set; } = string.Empty;
}