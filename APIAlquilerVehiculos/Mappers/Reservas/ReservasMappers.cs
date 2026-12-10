using APIAlquilerVehiculos.Models.Reservas;

public static class ReservasMappers
{

    public static Reserva ToEntity(
        this ReservaCreateRequestDto dto,
        long? trabajadorId)
    {
        return new Reserva
        {
            ClienteId = dto.ClienteId,
            TrabajadorId = trabajadorId,
            VehiculoId = dto.VehiculoId,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = DateTime.SpecifyKind(dto.FechaRecogida, DateTimeKind.Local).ToUniversalTime(),
            FechaDevolucion = DateTime.SpecifyKind(dto.FechaDevolucion, DateTimeKind.Local).ToUniversalTime(),
            Estado = Estado.Pendiente,
            Lineas = [],
            PrecioTotal = 0m
        };
    }
    public static Reserva ToEntity(
        this ReservaCreateByCategoryRequestDto dto,
        long? trabajadorId)
    {
        return new Reserva
        {
            ClienteId = dto.ClienteId,
            TrabajadorId = trabajadorId,
            Categoria = dto.Categoria,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = DateTime.SpecifyKind(dto.FechaRecogida, DateTimeKind.Local).ToUniversalTime(),
            FechaDevolucion = DateTime.SpecifyKind(dto.FechaDevolucion, DateTimeKind.Local).ToUniversalTime(),
            Estado = Estado.Pendiente,
            Lineas = [],
            PrecioTotal = 0m
        };
    }

    public static LineaReserva ToEntity(
        this LineaReservaCreateRequestDto dto)
    {
        return new LineaReserva
        {
            Tipo = dto.Tipo,
            Cantidad = dto.Cantidad,
            Concepto = string.Empty,
            PrecioUnitario = 0m,
            TipoPrecio = default,
            Subtotal = 0m
        };
    }

    public static ReservaDto ToDto(this Reserva reserva)
    {
        return new(
            reserva.Id,
            reserva.CodigoRefencia!,
            reserva.ClienteId,
            reserva.TrabajadorId,
            reserva.Categoria,
            reserva.VehiculoId!,
            reserva.FechaCreacion,
            reserva.FechaRecogida.ConvertirUtcAMadrid(),
            reserva.FechaDevolucion.ConvertirUtcAMadrid(),
            reserva.CalcularDiasAlquiler(),
            reserva.Estado,
            reserva.Lineas.Select(l => l.ToDto()).ToList(),
            reserva.Pagos.Select(l => l.ToResponse()).ToList(),
            reserva.PrecioTotal,
            reserva.Notas,
            RowVersion: reserva.RowVersion
        );
    }


    public static LineaReservaDto ToDto(this LineaReserva linea)
    {
        return new(
            linea.Id,
            linea.Tipo,
            linea.Concepto,
            linea.Cantidad,
            linea.PrecioUnitario,
            linea.TipoPrecio,
            linea.Subtotal
        );
    }
}