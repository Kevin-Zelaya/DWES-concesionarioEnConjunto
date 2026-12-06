
using APIAlquilerVehiculos.Entities.Cassandra;
using Cassandra;

namespace APIAlquilerVehiculos.Services.Cassandra;

/// <summary>
/// Servicio encargado de almacenar en Cassandra
/// los eventos relacionados con las reservas.
/// </summary>
public class ReservaEventoService : IReservaEventoService
{
    private readonly global::Cassandra.ISession _session;

    private readonly PreparedStatement _insertReservaStatement;
    private readonly PreparedStatement _insertDiaStatement;

    public ReservaEventoService(global::Cassandra.ISession session)
    {
        _session = session;

        // Inserta el evento en el historial de una reserva.
        _insertReservaStatement = _session.Prepare(@"
            INSERT INTO reserva_eventos (
                reserva_id,
                fecha_evento,
                evento_id,
                codigo_referencia,
                tipo_evento,
                vehiculo_id,
                modelo,
                categoria,
                polizas,
                fecha_recogida,
                fecha_devolucion
            )
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        ");

        // Inserta el evento agrupado por día.
        _insertDiaStatement = _session.Prepare(@"
            INSERT INTO eventos_por_dia (
                fecha_dia,
                fecha_evento,
                evento_id,
                reserva_id,
                codigo_referencia,
                tipo_evento,
                vehiculo_id,
                modelo,
                categoria,
                polizas,
                fecha_recogida,
                fecha_devolucion
            )
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        ");
    }

    /// <summary>
    /// Guarda un evento de reserva en las dos tablas de Cassandra.
    /// </summary>
    public async Task RegistrarEventoAsync(ReservaEvento evento)
    {
        // Primera inserción: historial de la reserva.
        var reservaStatement = _insertReservaStatement.Bind(
            evento.ReservaId,
            evento.FechaEvento,
            evento.EventoId,
            evento.CodigoReferencia,
            evento.TipoEvento,
            evento.VehiculoId,
            evento.Modelo,
            evento.Categoria,
            evento.Polizas,
            evento.FechaRecogida,
            evento.FechaDevolucion
        );

        // Obtenemos el día del evento para agruparlo.
        var fechaDia = new LocalDate(
            evento.FechaEvento.Year,
            evento.FechaEvento.Month,
            evento.FechaEvento.Day
        );

        // Segunda inserción: eventos agrupados por día.
        var diaStatement = _insertDiaStatement.Bind(
            fechaDia,
            evento.FechaEvento,
            evento.EventoId,
            evento.ReservaId,
            evento.CodigoReferencia,
            evento.TipoEvento,
            evento.VehiculoId,
            evento.Modelo,
            evento.Categoria,
            evento.Polizas,
            evento.FechaRecogida,
            evento.FechaDevolucion
        );

        await _session.ExecuteAsync(reservaStatement);
        await _session.ExecuteAsync(diaStatement);
    }
}
