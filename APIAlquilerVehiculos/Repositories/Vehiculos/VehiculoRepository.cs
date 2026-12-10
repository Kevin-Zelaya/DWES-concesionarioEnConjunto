using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace APIAlquilerVehiculos.Repositories.Vehiculos;

/// <summary>
/// Repositorio de Vehículos repository, acede a la base de datos desde el _context y gestiona la persistencia de datos
/// </summary>
public class VehiculoRepository : IVehiculosRepository
{
    /// <summary>
    /// Conexion entre la base de datos y el programa
    /// </summary>
    public AppDbContext _context;

    /// <summary>
    /// Avisa a los administradores conectados por SignalR
    /// </summary>
    private readonly INotificationService _notificationService;

    public VehiculoRepository(AppDbContext context, INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    /// <inheritdoc cref="GetAllAsync"/>
    public async Task<List<Vehiculo>> GetAllAsync(CancellationToken ct = default)
    {
        // IgnoreQueryFilters: para no perder los coches cuya marca esté dada de baja
        var vehiculos = await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(v => v.Activo == true)
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .ToListAsync(ct);

        Log.Information("[REPOSITORY-GETALL] Se recuperaron {Count} vehículos.", vehiculos.Count);

        return vehiculos;
    }

    /// <inheritdoc cref="GetPaginatedVehiculosAsync"/>
    public async Task<(List<Vehiculo> items, int count, int totalPages, bool HasPreviousPage, bool HasNextPage)>
        GetPaginatedVehiculosAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        // Obtener todos los registros disponibles
        var query = _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(v => v.Activo)
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes);

        // Calcular el total de registros
        int count = await query.CountAsync(ct);

        // Calcular el número total de páginas
        int totalPages = (int)Math.Ceiling((double)count / pageSize);

        // Obtener los vehiculos de la página solicitada
        List<Vehiculo> vehiculos = await query
            .OrderBy(f => f.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        bool hasPreviousPage = pageNumber > 1;
        bool hasNextPage = pageNumber < totalPages;

        Log.Information(
            "[REPOSITORY-GETPAGINATED] Se recuperaron {Count} vehículos de la página {PageNumber}.",
            vehiculos.Count,
            pageNumber);

        return (vehiculos, count, totalPages, hasPreviousPage, hasNextPage);
    }

    /// <inheritdoc cref="GetByIdAsync"/>
    public async Task<Vehiculo?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var vehiculo = await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .FirstOrDefaultAsync(v => v.Id == id && v.Activo == true, ct);

        if (vehiculo == null)
            Log.Warning("[REPOSITORY-GET] No se encontró el vehículo {Id}.", id);
        else
            Log.Information("[REPOSITORY-GET] Vehículo {Id} recuperado correctamente.", id);

        return vehiculo;
    }

    public async Task<List<Vehiculo>> GetByCategoriaAsync(CategoriaEnum categoria, CancellationToken ct = default)
    {
        var vehiculos = await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(v => v.categoria == categoria && v.Activo)
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .ToListAsync(ct);

        Log.Information(
            "[REPOSITORY-GET] Se recuperaron {Count} vehículos de la categoría {Categoria}.",
            vehiculos.Count,
            categoria);

        return vehiculos;
    }

    /// <inheritdoc cref="GetByMatriculaAsync"/>
    public async Task<Vehiculo?> GetByMatriculaAsync(string matricula, CancellationToken ct = default)
    {
        var vehiculo = await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .FirstOrDefaultAsync(v => v.Matricula == matricula && v.Activo == true, ct);

        // No es un aviso: al crear un vehículo lo normal es que la matrícula no exista
        if (vehiculo == null)
            Log.Information("[REPOSITORY-GET] No hay ningún vehículo con matrícula {Matricula}.", matricula);
        else
            Log.Information(
                "[REPOSITORY-GET] Vehículo con matrícula {Matricula} recuperado correctamente.",
                matricula);

        return vehiculo;
    }

    /// <inheritdoc cref="CreateAsync"/>
    public async Task<Vehiculo> CreateAsync(Vehiculo obj, CancellationToken ct = default)
    {
        obj.CreatedAt = DateTime.UtcNow;
        obj.UpdatedAt = DateTime.UtcNow;
        obj.Activo = true;
        obj.Id = null!;

        _context.Vehiculos.Add(obj);
        await _context.SaveChangesAsync(ct);

        await _context.Entry(obj)
            .Reference(v => v.Album)
            .LoadAsync(ct);

        Log.Information(
            "[REPOSITORY-CREATE] Vehículo creado correctamente con ID {Id} y matrícula {Matricula}.",
            obj.Id,
            obj.Matricula);

        await NotificarAsync(obj, "Creado", obj.Matricula, $"Se ha creado el vehículo {obj.Matricula}.");

        return obj;
    }

    /// <inheritdoc cref="UpdateAsync"/>
    public async Task<Vehiculo?> UpdateAsync(Vehiculo obj, CancellationToken ct = default)
    {
        var response = await _context.Vehiculos
            .FirstOrDefaultAsync(v => v.Id == obj.Id && v.Activo, ct);

        if (response == null)
        {
            Log.Warning("[REPOSITORY-UPDATE] No se encontró el vehículo {Id}.", obj.Id);
            return null;
        }

        var createdAt = response.CreatedAt;
        obj.CreatedAt = createdAt;
        obj.UpdatedAt = DateTime.UtcNow;

        _context.Entry(response).CurrentValues.SetValues(obj);
        await _context.SaveChangesAsync(ct);

        Log.Information("[REPOSITORY-UPDATE] Vehículo {Id} actualizado correctamente.", response.Id);

        await NotificarAsync(
            response,
            "Actualizado",
            response.Matricula,
            $"Se ha actualizado el vehículo {response.Matricula}.");

        return response;
    }

    /// <inheritdoc cref="UpdateEstado"/>
    public async Task<Vehiculo?> UpdateEstado(string id, EstadoEnum estadoEnum, CancellationToken ct = default)
    {
        var response = await _context.Vehiculos
            .IgnoreQueryFilters()
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .FirstOrDefaultAsync(v => v.Id == id && v.Activo == true, ct);

        if (response == null)
        {
            Log.Warning("[REPOSITORY-UPDATE] No se encontró el vehículo {Id}.", id);
            return null;
        }

        response.UpdatedAt = DateTime.UtcNow;
        response.Estado = estadoEnum;

        if (estadoEnum == EstadoEnum.Retirado)
        {
            response.DeletedAt = DateTime.UtcNow;
            response.Activo = false;
        }

        _context.Entry(response).CurrentValues.SetValues(response);
        await _context.SaveChangesAsync(ct);

        Log.Information("[REPOSITORY-UPDATE] Estado del vehículo {Id} actualizado a {Estado}.", id, estadoEnum);

        // Dentro de una transacción (reservas) no se notifica, porque el cambio todavía se puede deshacer
        if (_context.Database.CurrentTransaction is null)
            await NotificarAsync(
                response,
                "Actualizado",
                response.Matricula,
                $"El vehículo {response.Matricula} ha pasado a estado {estadoEnum}.");

        return response;
    }

    /// <inheritdoc cref="DeleteAsync"/>
    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var objt = await _context.Vehiculos
            .FirstOrDefaultAsync(v => v.Id == id && v.Activo == true, ct);

        if (objt == null)
        {
            Log.Warning("[REPOSITORY-DELETE] No se encontró el vehículo {Id}.", id);
            return false;
        }

        // La guardamos antes de añadirle (ELIMINADO)
        var matricula = objt.Matricula;

        objt.Matricula = $"{objt.Matricula}(ELIMINADO)";
        objt.UpdatedAt = DateTime.UtcNow;
        objt.DeletedAt = DateTime.UtcNow;
        objt.Activo = false;
        objt.Estado = EstadoEnum.Retirado;

        await _context.SaveChangesAsync(ct);

        Log.Information("[REPOSITORY-DELETE] Vehículo {Id} eliminado correctamente.", id);

        await NotificarAsync(objt, "Eliminado", matricula, $"Se ha eliminado el vehículo {matricula}.");

        return true;
    }

    /// <inheritdoc cref="BloquearVehiculoAsync"/>
    public async Task BloquearVehiculoAsync(string vehiculoId, CancellationToken ct = default)
    {
        await _context.Vehiculos
            .FromSqlInterpolated(
                $"SELECT * FROM \"Vehiculos\" WHERE \"Id\" = {vehiculoId} FOR UPDATE")
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(v => v.Id)
            .FirstOrDefaultAsync(ct);

        Log.Information("[REPOSITORY-LOCK] Vehículo {Id} bloqueado.", vehiculoId);
    }

    /// <summary>
    /// Notifica a los administradores un cambio en un vehículo.
    /// </summary>
    private Task NotificarAsync(Vehiculo vehiculo, string accion, string matricula, string mensaje)
    {
        return _notificationService.NotifyAdminsAsync(
            new ResourceNotification<string>
            {
                Resource = "Vehiculo",
                Action = accion,
                ResourceId = vehiculo.Id!,
                Message = mensaje,
                Data = new
                {
                    Matricula = matricula,
                    vehiculo.Modelo,
                    Estado = vehiculo.Estado.ToString()
                },
                CreatedAt = DateTime.UtcNow
            });
    }
}
