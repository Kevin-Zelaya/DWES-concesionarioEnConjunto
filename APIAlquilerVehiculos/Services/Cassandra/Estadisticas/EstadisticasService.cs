using Cassandra;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Reservas;
namespace APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using APIAlquilerVehiculos.Dtos.Estadisticas;

/// <summary>
/// Servicio encargado de calcular y almacenar las estadísticas de reservas en Cassandra.
/// </summary>
public class EstadisticasService : IEstadisticasService
{
    private readonly global::Cassandra.ISession _session;
    private readonly ILogger<EstadisticasService> _logger;
    private readonly IVehiculosRepository _vehiculosRepository;
    private readonly IReservaRepository _reservaRepository;

    /// <summary>
    /// Inicializa el servicio con la conexión a Cassandra y el logger.
    /// </summary>
    /// <param name="session">Sesión de conexión con Cassandra.</param>
    /// <param name="logger">Servicio para registrar información y errores.</param>
    public EstadisticasService(
        global::Cassandra.ISession session,
        ILogger<EstadisticasService> logger,
        IVehiculosRepository vehiculosRepository,
        IReservaRepository reservaRepository)
    {
        _session = session;
        _logger = logger;
        _vehiculosRepository = vehiculosRepository;
        _reservaRepository = reservaRepository;
    }

    /// <summary>
    /// Calcula las estadísticas de modelos, pólizas y categorías correspondientes a un mes.
    /// </summary>
    /// <param name="mes">Mes que se desea procesar.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    public async Task CalcularEstadisticasReservasMesAsync(
        DateOnly mes,
        CancellationToken ct = default)
    {
        // Normalizamos la fecha al primer día del mes.
        var primerDia = new DateOnly(mes.Year, mes.Month, 1);
        var ultimoDia = primerDia.AddMonths(1);

        // Diccionarios que almacenan los recuentos.
        var modelos = new Dictionary<string, int>();
        var polizas = new Dictionary<string, int>();
        var categorias = new Dictionary<string, int>();

        // Consulta los eventos de cada día del mes.
        var consultaEventos = _session.Prepare(@"
            SELECT tipo_evento, modelo, categoria, polizas
            FROM eventos_por_dia
            WHERE fecha_dia = ?
        ");

        for (var dia = primerDia; dia < ultimoDia; dia = dia.AddDays(1))
        {
            ct.ThrowIfCancellationRequested();

            var fechaCassandra = new LocalDate(
                dia.Year,
                dia.Month,
                dia.Day);

            var statement = consultaEventos.Bind(fechaCassandra);

            var resultados = await _session.ExecuteAsync(statement);

            foreach (var evento in resultados)
            {
                var tipoEvento = evento.GetValue<string>("tipo_evento");

                // Las reservas creadas cuentan para modelos y pólizas.
                if (tipoEvento == "ReservaCreada")
                {
                    var modelo = evento.GetValue<string>("modelo");

                    if (!string.IsNullOrWhiteSpace(modelo))
                    {
                        modelos[modelo] = modelos.GetValueOrDefault(modelo) + 1;
                    }

                    var polizasEvento =
                     evento.GetValue<IList<string>>("polizas") ?? new List<string>();

                    foreach (var poliza in polizasEvento)
                    {
                        if (!string.IsNullOrWhiteSpace(poliza))
                        {
                            polizas[poliza] =
                                polizas.GetValueOrDefault(poliza) + 1;
                        }
                    }
                }
                

                // Solo contamos categorías cuando el vehículo se recoge.
                if (tipoEvento == "VehiculoRecogido")
                {
                    var categoria = evento.GetValue<string>("categoria");

                    if (!string.IsNullOrWhiteSpace(categoria))
                    {
                        categorias[categoria] =
                            categorias.GetValueOrDefault(categoria) + 1;
                    }
                }
            }
        }

        // Guardamos los resultados en Cassandra.
        await GuardarEstadisticasModelosAsync(primerDia, modelos, ct);
        await GuardarEstadisticasPolizasAsync(primerDia, polizas, ct);
        await GuardarEstadisticasCategoriasAsync(primerDia, categorias, ct);
        await CalcularOcupacionMesAsync(primerDia, ultimoDia, ct);

       _logger.LogInformation(
         "Estadísticas de reservas calculadas para {Mes}.",
        primerDia.ToString("dd/MM/yyyy"));
        }
    

    /// <summary>
    /// Guarda el número de reservas realizadas por cada modelo durante un mes.
    /// </summary>
    private async Task GuardarEstadisticasModelosAsync(
        DateOnly mes,
        Dictionary<string, int> modelos,
        CancellationToken ct)
    {
        var insert = _session.Prepare(@"
            INSERT INTO estadisticas_modelos
                (mes, modelo, total_reservas)
            VALUES (?, ?, ?)
        ");

        var fechaMes = new LocalDate(mes.Year, mes.Month, mes.Day);

        foreach (var modelo in modelos)
        {
            ct.ThrowIfCancellationRequested();

            await _session.ExecuteAsync(
                insert.Bind(fechaMes, modelo.Key, modelo.Value));
        }
    }

    /// <summary>
    /// Guarda el número de contrataciones de cada póliza durante un mes.
    /// </summary>
    private async Task GuardarEstadisticasPolizasAsync(
        DateOnly mes,
        Dictionary<string, int> polizas,
        CancellationToken ct)
    {
        var insert = _session.Prepare(@"
            INSERT INTO estadisticas_polizas
                (mes, poliza, total_contrataciones)
            VALUES (?, ?, ?)
        ");

        var fechaMes = new LocalDate(mes.Year, mes.Month, mes.Day);

        foreach (var poliza in polizas)
        {
            ct.ThrowIfCancellationRequested();

            await _session.ExecuteAsync(
                insert.Bind(fechaMes, poliza.Key, poliza.Value));
        }
    }

    /// <summary>
    /// Guarda el número de alquileres realizados por cada categoría durante un mes.
    /// </summary>
    private async Task GuardarEstadisticasCategoriasAsync(
        DateOnly mes,
        Dictionary<string, int> categorias,
        CancellationToken ct)
    {
        var insert = _session.Prepare(@"
            INSERT INTO estadisticas_categorias
                (mes, categoria, total_alquileres)
            VALUES (?, ?, ?)
        ");

        var fechaMes = new LocalDate(mes.Year, mes.Month, mes.Day);

        foreach (var categoria in categorias)
        {
            ct.ThrowIfCancellationRequested();

            await _session.ExecuteAsync(
                insert.Bind(fechaMes, categoria.Key, categoria.Value));
        }
    }
    private async Task CalcularOcupacionMesAsync(
        DateOnly primerDia,
        DateOnly ultimoDia,
        CancellationToken ct)
{
    // Obtenemos todos los vehículos activos de la flota.
    var vehiculos = await _vehiculosRepository.GetAllAsync();

    var totalVehiculos = vehiculos.Count;

    var insert = _session.Prepare(@"
        INSERT INTO estadisticas_ocupacion (
            mes,
            fecha_dia,
            total_vehiculos,
            vehiculos_ocupados,
            porcentaje_ocupacion
        )
        VALUES (?, ?, ?, ?, ?)
    ");

    var fechaMes = new LocalDate(
        primerDia.Year,
        primerDia.Month,
        primerDia.Day);

    // Recorremos todos los días del mes.
    for (var dia = primerDia; dia < ultimoDia; dia = dia.AddDays(1))
    {
        ct.ThrowIfCancellationRequested();

        var inicioDia = DateTime.SpecifyKind(
            dia.ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Utc);

        var finDia = DateTime.SpecifyKind(
            dia.AddDays(1).ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Utc);

        // Buscamos las reservas que coinciden con este día.
        var reservas = await _reservaRepository
            .GetReservasParaEstadisticasAsync(inicioDia, finDia, ct);

        // Contamos los vehículos distintos que están reservados.
       var vehiculosOcupados = reservas
        .Select(r => r.VehiculoId)
        .Distinct()
        .Count();

        var porcentaje = totalVehiculos == 0
            ? 0
            : (double)vehiculosOcupados / totalVehiculos * 100;

        var fechaCassandra = new LocalDate(
            dia.Year,
            dia.Month,
            dia.Day);

        await _session.ExecuteAsync(
            insert.Bind(
                fechaMes,
                fechaCassandra,
                totalVehiculos,
                vehiculosOcupados,
                porcentaje));
    }
}
       
    /// <summary>
    /// Obtiene las estadísticas de reservas agrupadas por modelo.
    /// Si se indica un mes, consulta únicamente ese mes.
    /// Si no se indica, consulta desde enero de 2026 hasta el mes actual.
    /// </summary>
    public async Task<List<EstadisticaModeloDto>> ObtenerEstadisticasModelosAsync(DateOnly? mes = null)
    {
        var resultado = new List<EstadisticaModeloDto>();

        var primerMes = mes.HasValue
            ? new DateOnly(mes.Value.Year, mes.Value.Month, 1)
            : new DateOnly(2026, 1, 1);

        var ultimoMes = mes.HasValue
            ? primerMes
            : new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

        var consulta = _session.Prepare(@"
            SELECT modelo, total_reservas
            FROM estadisticas_modelos
            WHERE mes = ?
        ");

        for (var fecha = primerMes; fecha <= ultimoMes; fecha = fecha.AddMonths(1))
        {
            var fechaMes = new LocalDate(fecha.Year, fecha.Month, 1);
            var filas = await _session.ExecuteAsync(consulta.Bind(fechaMes));

            resultado.AddRange(filas.Select(r => new EstadisticaModeloDto
            {
                Mes = fecha,
                Modelo = r.GetValue<string>("modelo"),
                TotalReservas = r.GetValue<int>("total_reservas")
            }));
        }

        return resultado
            .OrderByDescending(r => r.Mes)
            .ThenByDescending(r => r.TotalReservas)
            .ToList();
    }

    /// <summary>
    /// Obtiene las estadísticas de contratación de pólizas.
    /// Si se indica un mes, consulta únicamente ese mes.
    /// Si no se indica, consulta desde enero de 2026 hasta el mes actual.
    /// </summary>
    public async Task<List<EstadisticaPolizaDto>> ObtenerEstadisticasPolizasAsync(DateOnly? mes = null)
    {
        var resultado = new List<EstadisticaPolizaDto>();

        var primerMes = mes.HasValue
            ? new DateOnly(mes.Value.Year, mes.Value.Month, 1)
            : new DateOnly(2026, 1, 1);

        var ultimoMes = mes.HasValue
            ? primerMes
            : new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

        var consulta = _session.Prepare(@"
            SELECT poliza, total_contrataciones
            FROM estadisticas_polizas
            WHERE mes = ?
        ");

        for (var fecha = primerMes; fecha <= ultimoMes; fecha = fecha.AddMonths(1))
        {
            var fechaMes = new LocalDate(fecha.Year, fecha.Month, 1);
            var filas = await _session.ExecuteAsync(consulta.Bind(fechaMes));

            resultado.AddRange(filas.Select(r => new EstadisticaPolizaDto
            {
                Mes = fecha,
                Poliza = r.GetValue<string>("poliza"),
                TotalContrataciones = r.GetValue<int>("total_contrataciones")
            }));
        }

        return resultado
            .OrderByDescending(r => r.Mes)
            .ThenByDescending(r => r.TotalContrataciones)
            .ToList();
    }

    /// <summary>
    /// Obtiene las estadísticas de alquileres agrupados por categoría.
    /// Si se indica un mes, consulta únicamente ese mes.
    /// Si no se indica, consulta desde enero de 2026 hasta el mes actual.
    /// </summary>
    public async Task<List<EstadisticaCategoriaDto>> ObtenerEstadisticasCategoriasAsync(DateOnly? mes = null)
    {
        var resultado = new List<EstadisticaCategoriaDto>();

        var primerMes = mes.HasValue
            ? new DateOnly(mes.Value.Year, mes.Value.Month, 1)
            : new DateOnly(2026, 1, 1);

        var ultimoMes = mes.HasValue
            ? primerMes
            : new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

        var consulta = _session.Prepare(@"
            SELECT categoria, total_alquileres
            FROM estadisticas_categorias
            WHERE mes = ?
        ");

        for (var fecha = primerMes; fecha <= ultimoMes; fecha = fecha.AddMonths(1))
        {
            var fechaMes = new LocalDate(fecha.Year, fecha.Month, 1);
            var filas = await _session.ExecuteAsync(consulta.Bind(fechaMes));

            resultado.AddRange(filas.Select(r => new EstadisticaCategoriaDto
            {
                Mes = fecha,
                Categoria = r.GetValue<string>("categoria"),
                TotalAlquileres = r.GetValue<int>("total_alquileres")
            }));
        }

        return resultado
            .OrderByDescending(r => r.Mes)
            .ThenByDescending(r => r.TotalAlquileres)
            .ToList();
    }

    /// <summary>
    /// Obtiene las estadísticas diarias de ocupación de la flota.
    /// Si se indica un mes, consulta únicamente ese mes.
    /// Si no se indica, consulta desde enero de 2026 hasta el mes actual.
    /// </summary>
    public async Task<List<EstadisticaOcupacionDto>> ObtenerEstadisticasOcupacionAsync(DateOnly? mes = null)
    {
        var resultado = new List<EstadisticaOcupacionDto>();

        var primerMes = mes.HasValue
            ? new DateOnly(mes.Value.Year, mes.Value.Month, 1)
            : new DateOnly(2026, 1, 1);

        var ultimoMes = mes.HasValue
            ? primerMes
            : new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

        var consulta = _session.Prepare(@"
            SELECT fecha_dia, total_vehiculos,
                vehiculos_ocupados, porcentaje_ocupacion
            FROM estadisticas_ocupacion
            WHERE mes = ?
        ");

        for (var fecha = primerMes; fecha <= ultimoMes; fecha = fecha.AddMonths(1))
        {
            var fechaMes = new LocalDate(fecha.Year, fecha.Month, 1);
            var filas = await _session.ExecuteAsync(consulta.Bind(fechaMes));

            resultado.AddRange(filas.Select(r =>
            {
                var fechaDia = r.GetValue<LocalDate>("fecha_dia");

                return new EstadisticaOcupacionDto
                {
                    FechaDia = new DateOnly(
                        fechaDia.Year,
                        fechaDia.Month,
                        fechaDia.Day),
                    TotalVehiculos = r.GetValue<int>("total_vehiculos"),
                    VehiculosOcupados = r.GetValue<int>("vehiculos_ocupados"),
                    PorcentajeOcupacion = r.GetValue<double>("porcentaje_ocupacion")
                };
            }));
        }

        return resultado
            .OrderBy(r => r.FechaDia)
            .ToList();
    }

}
