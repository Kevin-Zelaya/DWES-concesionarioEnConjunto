
using Cassandra;

namespace APIAlquilerVehiculos.Configuration.Initializers;

/// <summary>
/// Se encarga de crear las tablas necesarias en Cassandra
/// para almacenar los eventos de las reservas.
/// </summary>
public class CassandraInitializer
{
    private readonly Cassandra.ISession _session;

    public CassandraInitializer(Cassandra.ISession session)
    {
        _session = session;
    }

    /// <summary>
    /// Crea las tablas necesarias para almacenar los eventos.
    /// </summary>
    public void Initialize()
    {
        // Tabla para consultar los eventos de una reserva concreta.
        _session.Execute(@"
            CREATE TABLE IF NOT EXISTS reserva_eventos (
                reserva_id bigint,
                fecha_evento timestamp,
                evento_id uuid,
                codigo_referencia text,
                tipo_evento text,
                vehiculo_id text,
                modelo text,
                categoria text,
                polizas list<text>,
                fecha_recogida timestamp,
                fecha_devolucion timestamp,
                PRIMARY KEY ((reserva_id), fecha_evento, evento_id)
            ) WITH CLUSTERING ORDER BY (fecha_evento ASC)
        ");

        // Tabla para consultar todos los eventos de un día.
        // La utilizaremos posteriormente para calcular las estadísticas.
        _session.Execute(@"
            CREATE TABLE IF NOT EXISTS eventos_por_dia (
                fecha_dia date,
                fecha_evento timestamp,
                evento_id uuid,
                reserva_id bigint,
                codigo_referencia text,
                tipo_evento text,
                vehiculo_id text,
                modelo text,
                categoria text,
                polizas list<text>,
                fecha_recogida timestamp,
                fecha_devolucion timestamp,
                PRIMARY KEY ((fecha_dia), fecha_evento, evento_id)
            ) WITH CLUSTERING ORDER BY (fecha_evento ASC)
        ");

        // Estadísticas de reservas por modelo y mes.
        _session.Execute(@"
            CREATE TABLE IF NOT EXISTS estadisticas_modelos (
                mes date,
                modelo text,
                total_reservas int,
                PRIMARY KEY ((mes), modelo)
            )
        ");

        // Estadísticas de contrataciones de pólizas por mes.
        _session.Execute(@"
            CREATE TABLE IF NOT EXISTS estadisticas_polizas (
                mes date,
                poliza text,
                total_contrataciones int,
                PRIMARY KEY ((mes), poliza)
            )
        ");

        // Estadísticas de alquileres por categoría y mes.
        _session.Execute(@"
            CREATE TABLE IF NOT EXISTS estadisticas_categorias (
                mes date,
                categoria text,
                total_alquileres int,
                PRIMARY KEY ((mes), categoria)
            )
        ");

        // Estadísticas de ocupación diaria de la flota.
        _session.Execute(@"
            CREATE TABLE IF NOT EXISTS estadisticas_ocupacion (
                mes date,
                fecha_dia date,
                total_vehiculos int,
                vehiculos_ocupados int,
                porcentaje_ocupacion double,
                PRIMARY KEY ((mes), fecha_dia)
            ) WITH CLUSTERING ORDER BY (fecha_dia ASC)
        ");

    }
}
