using System.Net;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Extensions;
using APIAlquilerVehiculos.Mappers.Vehiculos;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
using APIAlquilerVehiculos.Repositories.Marcas;
using APIAlquilerVehiculos.Repositories.Taller;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using CSharpFunctionalExtensions;

namespace APIAlquilerVehiculos.Services.Vehiculo;

public class VehiculoService : IVehiculoService
{
    private readonly ICache _cache;
    private readonly IVehiculosRepository _vehiculosRepository;
    private readonly IParteRepository _parteRepository;
    private readonly IReservaRepository _reservaRepository;
    private readonly IImagenRepository _imagenRepository;
    private readonly IMarcaRepository _marcaRepository;

    public VehiculoService(
        ICache cache,
        IVehiculosRepository vehiculosRepository,
        IParteRepository parteRepository,
        IReservaRepository reservaRepository,
        IImagenRepository imagenRepository,
        IMarcaRepository marcaRepository)
    {
        _cache = cache;
        _vehiculosRepository = vehiculosRepository;
        _parteRepository = parteRepository;
        _reservaRepository = reservaRepository;
        _imagenRepository = imagenRepository;
        _marcaRepository = marcaRepository;
    }

    /// <inheritdoc cref="GetAllAsync"/>
    public async Task<Result<List<VehiculoResponseDto>, DomainError>> GetAllAsync(CancellationToken ct = default)
    {
        // Buscamos en el repository los datos
        var all = await _vehiculosRepository.GetAllAsync(ct);

        // Los pasamos a dtos de respuesta
        var all3 = all.Select(v => v.ToResponseDto()).ToList();

        // Y los devolvemos
        return Result.Success<List<VehiculoResponseDto>, DomainError>(all3);
    }

    /// <inheritdoc cref="GetPaginatedVehiculosAsync"/>
    public async Task<Result<(List<VehiculoResponseDto> items, int count, int totalPages, bool HasPreviousPage, bool HasNextPage), DomainError>>
        GetPaginatedVehiculosAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        // Comprobamos que los parámetros de paginación sean válidos.
        // Tanto el número de página como el tamaño deben ser mayores que 0.
        if (pageNumber < 1 || pageSize < 1)
            return Result.Failure<
                (List<VehiculoResponseDto> items, int count, int totalPages,
                bool HasPreviousPage, bool HasNextPage), DomainError>(
                new DomainError(
                    "Los parámetros de paginación no son válidos.",
                    HttpStatusCode.BadRequest));

        // Solicitamos al repositorio los vehiculos correspondientes a esa página.
        var resultado = await _vehiculosRepository.GetPaginatedVehiculosAsync(pageNumber, pageSize, ct);

        // Convertimos los vehiculos obtenidas a DTOs.
        var vehiculosDto = resultado.items.Select(m => VehiculoMapper.ToResponseDto(m)).ToList();

        if (pageNumber > Math.Max(resultado.totalPages, 1))
            return Result.Failure<
                (List<VehiculoResponseDto> items, int count, int totalPages,
                bool HasPreviousPage, bool HasNextPage), DomainError>(
                new DomainError(
                    $"La página {pageNumber} no existe. Hay {resultado.totalPages} páginas.",
                    HttpStatusCode.BadRequest));

        // Devolvemos las marcas junto con la información de paginación.
        return Result.Success<
            (List<VehiculoResponseDto> items, int count, int totalPages,
            bool HasPreviousPage, bool HasNextPage), DomainError>(
            (vehiculosDto, resultado.count, resultado.totalPages,
                resultado.HasPreviousPage, resultado.HasNextPage));
    }

    /// <inheritdoc cref="GetCatalogosAsync"/>
    public async Task<Result<(List<VehiculoCatalogoResponseDto>, int), DomainError>> GetCatalogosAsync(
        DateTime inicio,
        DateTime? final = null,
        CategoriaEnum? categoria = null,
        CancellationToken ct = default,
        int pageSice = 10,
        int currentPage = 1)
    {
        static Result<(List<VehiculoCatalogoResponseDto>, int), DomainError> Error(string mensaje) =>
            Result.Failure<(List<VehiculoCatalogoResponseDto>, int), DomainError>(ConflictError.Business(mensaje));

        // Si no hay fecha de devolución, calculamos con 30 días
        var fin = final ?? inicio.AddDays(30);

        // 1. Validaciones que no necesitan la base de datos
        if (pageSice <= 0 || currentPage <= 0)
            return Error("El tamaño de la página y el número de página deben ser mayores que 0");

        if (!inicio.FechaMayorQueHoy())
            return Error("La fecha de recogida no puede ser anterior a la fecha actual");

        if (!inicio.FechasValidas(fin, 24))
            return Error("La devolución debe ser al menos 24 horas posterior a la recogida");

        if (fin > inicio.AddDays(30))
            return Error("No se puede alquilar un vehículo por más de 30 días");

        // 2. Horario de la oficina
        var oficina = await _reservaRepository.GetOficinaById(1, ct);
        if (oficina is null)
            return Error("No existe ninguna oficina en la base de datos");

        if (!oficina.EstaDentroDelHorario(inicio))
            return Error("La fecha de recogida debe estar dentro del horario de oficina");

        // Solo si el usuario ha elegido la fecha de devolución
        if (final.HasValue && !oficina.EstaDentroDelHorario(final.Value))
            return Error("La fecha de devolución debe estar dentro del horario de oficina");

        // 3. Filtramos y ordenamos
        var candidatos = (await _vehiculosRepository.GetAllAsync(ct))
            .Where(v => v.Estado == EstadoEnum.Disponible &&
                        (!categoria.HasValue || v.categoria == categoria.Value))
            .OrderBy(v => v.precioPorDia)
            .ThenBy(v => v.Id);

        var disponibles = new List<Models.Vehiculo>();
        foreach (var v in candidatos)
        {
            if (!await _reservaRepository.ExistsReservaSolapadaAsync(v.Id!, inicio, fin, null, ct))
                disponibles.Add(v);
        }

        // 4. Comprobamos la página
        var totalPages = (int)Math.Ceiling(disponibles.Count / (double)pageSice);
        if (currentPage > Math.Max(totalPages, 1))
            return Result.Failure<(List<VehiculoCatalogoResponseDto>, int), DomainError>(
                new DomainError(
                    $"La página {currentPage} no existe. Hay {totalPages} páginas.",
                    HttpStatusCode.BadRequest));

        // 5. Paginamos, con los mismos días que cobrará la reserva
        var dias = Reserva.CalcularDiasAlquiler(inicio, fin);

        // TODO: calcular la valoración media de cada vehículo
        var pagina = disponibles
            .Skip((currentPage - 1) * pageSice)
            .Take(pageSice)
            .Select(v => v.ToCatalogoResponseDto(v.precioPorDia * dias, 0))
            .ToList();

        // Devolvemos la página y el total de vehículos disponibles (no el número de páginas)
        return Result.Success<(List<VehiculoCatalogoResponseDto>, int), DomainError>((pagina, disponibles.Count));
    }

    /// <inheritdoc cref="GetByIdAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> GetByIdAsync(
        string id,
        CancellationToken ct = default)
    {
        // La caché la consulta antes el controlador (cache-aside), aquí siempre vamos a la base de datos
        var rest = await _vehiculosRepository.GetByIdAsync(id, ct);

        // Devolvemos un erro en caso de no encontrarlo y el vehículo en caso de encontrarlo
        return rest == null
            ? Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"))
            : Result.Success<VehiculoResponseDto, DomainError>(VehiculoMapper.ToResponseDto(rest));
    }

    /// <inheritdoc cref="GetByMatriculaAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> GetByMatriculaAsync(
        string matricula,
        DateTime inicio,
        CancellationToken ct = default,
        DateTime? final = null)
    {
        static Result<VehiculoResponseDto, DomainError> Error(string mensaje) =>
            Result.Failure<VehiculoResponseDto, DomainError>(ConflictError.Business(mensaje));

        // Si no hay fecha de devolución, calculamos con 30 días
        var fin = final ?? inicio.AddDays(30);

        // Fechas
        if (!inicio.FechaMayorQueHoy())
            return Error("La fecha de recogida no puede ser anterior a la fecha actual");

        if (!inicio.FechasValidas(fin, 24))
            return Error("La devolución debe ser al menos 24 horas posterior a la recogida");

        if (fin > inicio.AddDays(30))
            return Error("No se puede alquilar un vehículo por más de 30 días");

        // Horario de oficina
        var oficina = await _reservaRepository.GetOficinaById(1, ct);
        if (oficina is null)
            return Error("No existe ninguna oficina en la base de datos");

        if (!oficina.EstaDentroDelHorario(inicio))
            return Error("La fecha de recogida debe estar dentro del horario de oficina");

        // Solo si el usuario ha elegido la fecha de devolución
        if (final.HasValue && !oficina.EstaDentroDelHorario(final.Value))
            return Error("La fecha de devolución debe estar dentro del horario de oficina");

        // Buscamos el coche
        matricula = matricula.Trim().ToUpperInvariant();
        var vehiculo = await _vehiculosRepository.GetByMatriculaAsync(matricula, ct);
        if (vehiculo is null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.Messagee($"No existe un vehiculo con la matricula {matricula}"));

        // Comprobamos que esté libre en esas fechas
        if (vehiculo.Estado == EstadoEnum.EnMantenimiento ||
            await _reservaRepository.ExistsReservaSolapadaAsync(vehiculo.Id!, inicio, fin, null, ct))
            return Error(
                $"El vehículo {matricula} no está disponible en esas fechas Esta en estado {vehiculo.Estado}");

        // PrecioPorDia devuelve el precio total del periodo, con los mismos días que cobrará la reserva
        var dto = vehiculo.ToResponseDto();
        dto.PrecioPorDia = vehiculo.precioPorDia * Reserva.CalcularDiasAlquiler(inicio, fin);

        return Result.Success<VehiculoResponseDto, DomainError>(dto);
    }

    /// <inheritdoc cref="CreateAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> CreateAsync(
        VehiculoCreateDto dto,
        CancellationToken ct = default)
    {
        var existMarca = await _marcaRepository.GetByIdAsync(dto.MarcaId, ct);
        if (existMarca == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.Messagee($"La marca {dto.MarcaId} no existe"));

        var existMatricula = await _vehiculosRepository.GetByMatriculaAsync(dto.Matricula, ct);
        if (existMatricula != null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.Messagee($"Ya existe un vehiculo con la matricula {dto.Matricula}"));

        var album = await _imagenRepository.CreateAlbumAsync();
        if (album == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                ConflictError.Business("No se pudo crear el album de imagenes para el vehiculo"));

        var toCreate = dto.ToVehiculo();
        toCreate.Album = album;
        toCreate.AlbumId = album.Id;

        var vehiculo = await _vehiculosRepository.CreateAsync(toCreate, ct);

        var response = VehiculoMapper.ToResponseDto(vehiculo);
        response.Marca = existMarca.Nombre;

        // Hay un vehículo nuevo, los listados guardados ya no valen
        await _cache.RemoveAsync(VehiculoCacheKeys.Version);

        return Result.Success<VehiculoResponseDto, DomainError>(response);
    }

    /// <inheritdoc cref="UpdateAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> UpdateAsync(
        string id,
        VehiculoUpdateDto dto,
        CancellationToken ct = default)
    {
        if (dto.Matricula != null)
        {
            // conflicto por matriculate repetida
            var existMatricula = await _vehiculosRepository.GetByMatriculaAsync(dto.Matricula, ct);
            if (existMatricula != null && existMatricula.Id != id)
                return Result.Failure<VehiculoResponseDto, DomainError>(
                    NotFoundError.Messagee($"Ya existe un vehiculo con la matricula {dto.Matricula}"));
        }

        // conflicto por la falta de existencia del objeto a actualizar
        var exist = await _vehiculosRepository.GetByIdAsync(id);
        if (exist == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.FromResource("vehiculo", $"{id}"));

        // no se podr cambiar el estado en un update se devera usar update estado
        dto.Estado = exist.Estado;

        dto.Acriss ??= exist.Acriss;
        dto.Matricula ??= exist.Matricula;
        dto.Modelo ??= exist.Modelo;
        dto.Activo ??= exist.Activo;
        dto.Autonomia ??= exist.Autonomia;
        dto.Color ??= exist.Color;
        dto.Combustible ??= exist.Combustible;
        dto.Maletero ??= exist.Maletero;
        dto.NumeroPlazas ??= exist.NumeroPlazas;
        dto.PrecioPorDia ??= exist.precioPorDia;
        dto.UltimaRevision ??= exist.UltimaRevision;
        dto.MarcaId ??= exist.MarcaId;
        dto.ConcesionarioId ??= exist.Concesionario_id;
        dto.Imagenes = exist.AlbumId;
        dto.Categoria ??= exist.categoria;

        // Si cambia la marca, comprobamos que exista la nueva
        var marca = exist.Marca;
        if (dto.MarcaId != exist.MarcaId)
        {
            marca = await _marcaRepository.GetByIdAsync(dto.MarcaId.Value, ct);
            if (marca == null)
                return Result.Failure<VehiculoResponseDto, DomainError>(
                    NotFoundError.Messagee($"La marca {dto.MarcaId} no existe"));
        }

        var vehiculo = dto.ToVehiculo();
        vehiculo.Id = id;
        vehiculo.Album = exist.Album;
        vehiculo.Marca = marca;

        await _vehiculosRepository.UpdateAsync(vehiculo, ct);

        var response = vehiculo.ToResponseDto();
        await ActualizarEnCache(response);

        return Result.Success<VehiculoResponseDto, DomainError>(response);
    }

    /// <inheritdoc cref="UpdateEstado"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> UpdateEstado(
        string id,
        EstadoEnum estadoEnum,
        CancellationToken ct = default)
    {
        // conflicto por la falta de existencia del objeto a actualizar
        var exist = await _vehiculosRepository.GetByIdAsync(id);
        if (exist == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.FromResource("vehiculo", $"{id}"));

        // no se puede pasar a disponible con partes abiertos
        if (estadoEnum == EstadoEnum.Disponible && await _parteRepository.TieneParteAbiertoAsync(id, ct))
            return ConflictError.Business(
                "No se puede pasar a disponible un vehiculo con reservas o partes activos");

        // no se puede pasar a disponible con reservas activas
        if (estadoEnum == EstadoEnum.Disponible && await _reservaRepository.ExistenReservasActivasAsync(exist, ct))
            return ConflictError.Business("No se puede pasar a disponible un vehiculo con reservas activas");

        // no se puede pasar ha reservado con partes abiertos
        if (estadoEnum == EstadoEnum.Reservado && await _parteRepository.TieneParteAbiertoAsync(id, ct))
            return ConflictError.Business("No se puede pasar a reservado un vehiculo con partes activos");

        // no se puede pasar a en alquiler si teiene partes abiertos
        if (estadoEnum == EstadoEnum.EnAlquiler && await _parteRepository.TieneParteAbiertoAsync(id, ct))
            return ConflictError.Business("No se puede pasar a EnAlquiler un vehiculo con partes activos");

        // no puede pasar a Mantenimiento con reservas aviertas
        if (estadoEnum == EstadoEnum.EnMantenimiento && await _reservaRepository.ExistenReservasActivasAsync(exist, ct))
            return ConflictError.Business("No se puede pasar a Mantenimiento un vehiculo con reservas activas");

        // no puede pasar ha retirado con partes aviertos
        if (estadoEnum == EstadoEnum.Retirado && await _parteRepository.TieneParteAbiertoAsync(id, ct))
            return ConflictError.Business(
                "No se puede pasar a retirado un vehiculo con reservas o partes activos");

        // no puede pasar ha retirado con reservas abiertas
        if (estadoEnum == EstadoEnum.Retirado && await _reservaRepository.ExistenReservasActivasAsync(exist, ct))
            return ConflictError.Business(
                "No se puede pasar a retirado un vehiculo con reservas o partes activos");

        var hev = await _vehiculosRepository.UpdateEstado(id, estadoEnum, ct);
        if (hev == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.FromResource("vehiculo", $"{id}"));

        // Guardamos el nuevo estado para que no se siga devolviendo el anterior
        var response = hev.ToResponseDto();
        await ActualizarEnCache(response);

        return Result.Success<VehiculoResponseDto, DomainError>(response);
    }

    /// <inheritdoc cref="DeleteAsync"/>
    public async Task<UnitResult<DomainError>> DeleteAsync(string id, CancellationToken ct = default)
    {
        // no eliminar en caso de que no exista
        var exist = await _vehiculosRepository.GetByIdAsync(id);
        if (exist == null)
            return UnitResult.Failure<DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));

        // no eliminar en caso de que no este en estado disponible
        if (exist.Estado != EstadoEnum.Disponible)
            return UnitResult.Failure<DomainError>(
                ConflictError.Business($"No se puede eliminar un vehiculo que no este en estado Disponible"));

        // no eliminar en caso de que existan partes abiertos
        if (await _parteRepository.TieneParteAbiertoAsync(id))
            return UnitResult.Failure<DomainError>(
                ConflictError.Business($"No se puede eliminar un vehiculo con partes activos"));

        // no eliminar en caso de que existan reservas activas de este vehiculo
        if (await _reservaRepository.ExistenReservasActivasAsync(exist, ct))
            return UnitResult.Failure<DomainError>(
                ConflictError.Business($"No se puede eliminar un vehiculo con reservas activas"));

        var deleted = await _vehiculosRepository.DeleteAsync(id);
        if (deleted == false)
            return UnitResult.Failure<DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));

        await BorrarDeCache(id);

        // Eliminamos el album de imagenes asociado al vehiculo
        await _imagenRepository.DeleteAlbumAsync(exist.AlbumId);

        return UnitResult.Success<DomainError>();
    }

    /// <inheritdoc cref="AñadirImagen"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> AñadirImagen(
        string id,
        string imagen,
        CancellationToken ct = default)
    {
        var vehiculo = await _vehiculosRepository.GetByIdAsync(id, ct);
        if (vehiculo is null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", id));

        var result = await _imagenRepository.AddImagenAsync(imagen, vehiculo.AlbumId, ct);
        if (result == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                ConflictError.Business("No se pudo añadir la imagen al vehiculo"));

        // Las fotos han cambiado
        await BorrarDeCache(id);

        return Result.Success<VehiculoResponseDto, DomainError>(vehiculo.ToResponseDto());
    }

    /// <inheritdoc cref="BorrarImagen"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> BorrarImagen(
        string id,
        Guid imagen,
        CancellationToken ct = default)
    {
        var vehiculo = await _vehiculosRepository.GetByIdAsync(id, ct);
        if (vehiculo is null)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                NotFoundError.FromResource("vehiculo", $"{id}"));

        var result = await _imagenRepository.DeleteImagenAsync(imagen, vehiculo.AlbumId, ct);
        if (!result)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                ConflictError.Business("No se pudo eliminar la imagen al vehiculo"));

        // Las fotos han cambiado
        await BorrarDeCache(id);

        return Result.Success<VehiculoResponseDto, DomainError>(vehiculo.ToResponseDto());
    }

    /// <summary>
    /// Guarda en la caché los datos nuevos del vehículo e invalida los listados.
    /// Si el vehículo ha dejado de estar activo, lo borra de la caché.
    /// </summary>
    private async Task ActualizarEnCache(VehiculoResponseDto vehiculo)
    {
        if (!vehiculo.Activo)
        {
            await BorrarDeCache(vehiculo.Id);
            return;
        }

        await _cache.SetAsync(VehiculoCacheKeys.PorId(vehiculo.Id), vehiculo, VehiculoCacheKeys.Duracion);
        await _cache.RemoveAsync(VehiculoCacheKeys.Version);
    }

    /// <summary>
    /// Borra el vehículo de la caché e invalida los listados.
    /// </summary>
    private async Task BorrarDeCache(string id)
    {
        await _cache.RemoveAsync(VehiculoCacheKeys.PorId(id));
        await _cache.RemoveAsync(VehiculoCacheKeys.Version);
    }
}
