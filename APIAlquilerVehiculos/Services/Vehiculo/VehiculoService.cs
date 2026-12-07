using System.Net;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Errors.Vehiculo;
using APIAlquilerVehiculos.Mappers.Vehiculos;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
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
    
    public VehiculoService(ICache cache, IVehiculosRepository vehiculosRepository, IParteRepository parteRepository, IReservaRepository reservaRepository, IImagenRepository imagenRepository)
    {
        _cache = cache;
        _vehiculosRepository = vehiculosRepository;
        _parteRepository = parteRepository;
        _reservaRepository = reservaRepository;
        _imagenRepository = imagenRepository;
    }
    
    /// <inheritdoc cref="GetAllAsync"/>
    public async Task<Result<List<VehiculoResponseDto>, DomainError>> GetAllAsync(CancellationToken ct = default)
    {
        //Buscamos en el repository los datos
        var all = await _vehiculosRepository.GetAllAsync(ct);
        //Los pasamos a dtos de respuesta 
        var all3 = all.Select(v => v.ToResponseDto()).ToList();
        //Y los devolvemos
        return Result.Success<List<VehiculoResponseDto>, DomainError>(all3);
    }
    
    /// <inheritdoc cref="GetCatalogosAsync"/>
    public async Task<Result<List<VehiculoCatalogoResponseDto>, DomainError>> GetCatalogosAsync(DateTime inicio, DateTime? final = null, CategoriaEnum? categoria = null, CancellationToken ct = default, int pageSice = 10, int currentPage = 1)
    {
        if(pageSice <= 0 || currentPage <= 0)
            return Result.Failure<List<VehiculoCatalogoResponseDto>, DomainError>(
                ConflictError.Business("El tamaño de la página y el número de página deben ser valores positivos y mayores que 0"));

        if(!inicio.FechaMayorQueHoy())
            return Result.Failure<List<VehiculoCatalogoResponseDto>, DomainError>(
                ConflictError.Business("La fecha de recogida no puede ser anterior a la fecha actual"));

        if (!inicio.FechaMayorOIgualQueRecogida(final))
            return Result.Failure<List<VehiculoCatalogoResponseDto>, DomainError>(
                ConflictError.Business("La fecha de devolución no puede ser anterior o igual a la fecha de recogida"));

        if (inicio.DiferenciaEntreFechas(final) > 30)
            return Result.Failure<List<VehiculoCatalogoResponseDto>, DomainError>(
                ConflictError.Business("No se puede alquilar un vehiculo por mas de 30 dias"));

        var diasDeAlquiler = final == null? 30: (final.Value - inicio).Days;
        //Buscamos en el repository los datos
        var all = await _vehiculosRepository.GetAllAsync(ct);
        
        //Los pasamos a dtos de respuesta 
        var all3 = all.
            Where(v => 
                v.Estado == EstadoEnum.Disponible && 
                (!categoria.HasValue || v.categoria == categoria.Value)
                //Comprobamos que no existan reservas solapadas con las fechas de busqueda
                && !_reservaRepository.ExistsReservaSolapadaAsync(v.Id!, inicio, final ?? inicio.AddDays(30), null, ct).Result)
            
            //filtra por estado para que solo devuelva los disponibles y por categoria en caso de que no sea nula
            .Select(v => 
                v.ToCatalogoResponseDto((v.precioPorDia * (decimal)diasDeAlquiler), 0))
            //Asignamos el precio según los días de alquiler y la media de las valoraciones de cada vehículo
            //PAginacion
            .Skip((currentPage - 1) * pageSice)
            .Take(pageSice)
            .ToList();
            /*
             * TODO: Implementar la lógica para calcular la valoración media de cada vehículo.
             * El metodo debe ser asincrono para no ralentizar la ejecución.
             */
        //Y los devolvemos
        return Result.Success<List<VehiculoCatalogoResponseDto>, DomainError>(all3);
    }

    /// <inheritdoc cref="GetByIdAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> GetByIdAsync(string id, CancellationToken ct = default)
    {
        // Buscamos en la caché, si no se encuentra se busca en el repositorio
        var rest = await _cache.GetTAsync<Models.Vehiculo>(id) ?? await _vehiculosRepository.GetByIdAsync(id);

        // Almacenamos en la cache en caso de no ser nulo
        if (rest != null) await _cache.SetAsync(rest.Id!,rest);
        
        // Devolvemos un erro en caso de no encontrarlo y el vehículo en caso de encontrarlo 
        return rest == null
            ? Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"))
            : Result.Success<VehiculoResponseDto, DomainError>(VehiculoMapper.ToResponseDto(rest));
    }

    /// <inheritdoc cref="GetByMatriculaAsync"/>
    public async Task<Result<VehiculoResponseDto,DomainError>> GetByMatriculaAsync(string matricula,DateTime inicio, CancellationToken ct = default, DateTime? final = null)
    {
        if(!inicio.FechaMayorQueHoy())
            return Result.Failure<VehiculoResponseDto, DomainError>(
                ConflictError.Business("La fecha de recogida no puede ser anterior a la fecha actual"));

        if (!inicio.FechaMayorOIgualQueRecogida(final))
            return Result.Failure<VehiculoResponseDto, DomainError>(
                ConflictError.Business("La fecha de devolución no puede ser anterior o igual a la fecha de recogida"));

        if (inicio.DiferenciaEntreFechas(final) > 30)
            return Result.Failure<VehiculoResponseDto, DomainError>(
                ConflictError.Business("No se puede alquilar un vehiculo por mas de 30 dias"));

        // Buscamos en la caché, si no se encuentra se busca en el repositorio
        var rest = await _cache.GetTAsync<Models.Vehiculo>(matricula) ?? await _vehiculosRepository.GetByMatriculaAsync(matricula, ct);
        
        // Almacenamos en la cache en caso de no ser nulo
        if (rest != null)
        {
            await _cache.SetAsync(rest.Matricula,rest);
            rest.precioPorDia = inicio.DiferenciaEntreFechas(final)*rest.precioPorDia;
            return Result.Success<VehiculoResponseDto, DomainError>(rest.ToResponseDto());
        }
        
        // Devolvemos un erro en caso de no encontrarlo y el vehículo en caso de encontrarlo 
        return Result.Failure<VehiculoResponseDto, DomainError>(
            NotFoundError.Messagee($"No existe un vehiculo con la matricula {matricula}"));
    }

    /// <inheritdoc cref="CreateAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> CreateAsync(VehiculoCreateDto dto, CancellationToken ct = default)
    {
        var existMatricula = await _vehiculosRepository.GetByMatriculaAsync(dto.Matricula, ct); 
        if (existMatricula != null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.Messagee($"Ya existe un vehiculo con la matricula {dto.Matricula}"));
        
        var album = await _imagenRepository.CreateAlbumAsync();
        if (album == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(ConflictError.Business("No se pudo crear el album de imagenes para el vehiculo"));

        var toCreate = dto.ToVehiculo();
        toCreate.Album = album;
        toCreate.AlbumId = album.Id;
        var vehiculo = await _vehiculosRepository.CreateAsync(toCreate, ct);
        var response = VehiculoMapper.ToResponseDto(vehiculo);
        return Result.Success<VehiculoResponseDto, DomainError>(response);
    }

    /// <inheritdoc cref="UpdateAsync"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> UpdateAsync(string id, VehiculoUpdateDto dto, CancellationToken ct = default)
    {
        //conflicto por matriculate repetida
        var existMatricula = await _vehiculosRepository.GetByMatriculaAsync(dto.Matricula!, ct); 
        if (existMatricula != null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.Messagee($"Ya existe un vehiculo con la matricula {dto.Matricula}"));

        //conflicto por la falta de existencia del objeto a actualizar
        var exist = await _vehiculosRepository.GetByIdAsync(id);
        if (exist == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));
        
        //no se podr cambiar el estado en un update se devera usar update estado
        dto.Estado = exist.Estado;
        
        dto.Acriss ??= exist.Acriss;
        dto.Matricula ??= exist.Matricula;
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
        
        var vehiculo = VehiculoMapper.ToVehiculo(dto);
        vehiculo.Id = id;
         
        await _vehiculosRepository.UpdateAsync(vehiculo);
        
        await _cache.SetAsync(id, vehiculo);
        
        return Result.Success<VehiculoResponseDto, DomainError>(VehiculoMapper.ToResponseDto(vehiculo));
    }

    /// <inheritdoc cref="DeleteAsync"/>
    public async Task<UnitResult<DomainError>> DeleteAsync(string id, CancellationToken ct = default)
    {
        // no eliminar en caso de que no exista
        var exist = await _vehiculosRepository.GetByIdAsync(id);
        if (exist == null)
            return UnitResult.Failure<DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));
        
        // no eliminar en caso de que no este en estado disponible
        if (exist.Estado != EstadoEnum.Disponible )
            return UnitResult.Failure<DomainError>(ConflictError.Business($"No se puede eliminar un vehiculo que no este en estado Disponible"));
        
        // no eliminar en caso de que existan partes abiertos
        if (await _parteRepository.TieneParteAbiertoAsync(id))
            return UnitResult.Failure<DomainError>(ConflictError.Business($"No se puede eliminar un vehiculo con partes activos"));

        // no eliminar en caso de que existan reservas activas de este vehiculo
        if (await _reservaRepository.ExistenReservasActivasAsync(exist, ct))
            return UnitResult.Failure<DomainError>(ConflictError.Business($"No se puede eliminar un vehiculo con reservas activas"));

        var deleted = await _vehiculosRepository.DeleteAsync(id);

        if (deleted == false)
            return UnitResult.Failure<DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));

        await _cache.RemoveAsync(id);
        
        // Eliminamos el album de imagenes asociado al vehiculo
        await _imagenRepository.DeleteAlbumAsync(exist.AlbumId);
        
        return UnitResult.Success<DomainError>();
    }
    
    /// <inheritdoc cref="GetPaginatedVehiculosAsync"/>
    public async Task<Result<(List<VehiculoResponseDto> items, int count, int totalPages, bool HasPreviousPage, bool HasNextPage), DomainError>> GetPaginatedVehiculosAsync(int pageNumber, int pageSize, CancellationToken ct = default)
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
        var resultado = await _vehiculosRepository.GetPaginatedVehiculosAsync(
            pageNumber, pageSize, ct);

        // Convertimos los vehiculos obtenidas a DTOs.
        var vehiculosDto = resultado.items.Select(m => VehiculoMapper.ToResponseDto(m)).ToList();

        // Devolvemos las marcas junto con la información de paginación.
        return Result.Success<
            (List<VehiculoResponseDto> items, int count, int totalPages,
            bool HasPreviousPage, bool HasNextPage), DomainError>(
            (vehiculosDto, resultado.count, resultado.totalPages,
                resultado.HasPreviousPage, resultado.HasNextPage));
    }
    
    /// <inheritdoc cref="UpdateEstado"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> UpdateEstado(string id, EstadoEnum estadoEnum, CancellationToken ct = default)
    {
        //conflicto por la falta de existencia del objeto a actualizar
        var exist = await _vehiculosRepository.GetByIdAsync(id);
        if (exist == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));
        
        // no se puede pasar a disponible con partes abiertos 
        if (estadoEnum == EstadoEnum.Disponible && await _parteRepository.TieneParteAbiertoAsync(id, ct))
            return ConflictError.Business("No se puede pasar a disponible un vehiculo con reservas o partes activos");
        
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
        if (estadoEnum == EstadoEnum.EnMantenimiento && await _reservaRepository.ExistenReservasActivasAsync(exist, ct) )
            return ConflictError.Business("No se puede pasar a Mantenimiento un vehiculo con reservas activas");
        
        // no puede pasar ha retirado con partes aviertos
        if (estadoEnum == EstadoEnum.Retirado && await _parteRepository.TieneParteAbiertoAsync(id, ct))
            return ConflictError.Business("No se puede pasar a retirado un vehiculo con reservas o partes activos");

        // no puede pasar ha retirado con reservas abiertas
        if (estadoEnum == EstadoEnum.Retirado && await _reservaRepository.ExistenReservasActivasAsync(exist, ct))
            return ConflictError.Business("No se puede pasar a retirado un vehiculo con reservas o partes activos");
        
        var hev = await _vehiculosRepository.UpdateEstado(id, estadoEnum, ct);

        if (hev == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));
        
        return Result.Success<VehiculoResponseDto, DomainError>(VehiculoMapper.ToResponseDto(hev));
    }
    
    
    /// <inheritdoc cref="AñadirImagen"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> AñadirImagen(string id, string imagen, CancellationToken ct = default)
    {
        var vehiculo = await _vehiculosRepository.GetByIdAsync(id, ct);
        if(vehiculo is null) return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", id));
        var result = await _imagenRepository.AddImagenAsync(imagen, vehiculo.AlbumId, ct);
        
        if(result == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(ConflictError.Business("No se pudo añadir la imagen al vehiculo"));
        
        return Result.Success<VehiculoResponseDto, DomainError>(vehiculo.ToResponseDto());
    }
    
    
    /// <inheritdoc cref="BorrarImagen"/>
    public async Task<Result<VehiculoResponseDto, DomainError>> BorrarImagen(string id, Guid imagen, CancellationToken ct = default)
    {
        var vehiculo = await _vehiculosRepository.GetByIdAsync(id, ct);
        if(vehiculo is null)
        if(vehiculo!.AlbumId == null)
            return Result.Failure<VehiculoResponseDto, DomainError>(NotFoundError.FromResource("vehiculo", $"{id}"));
            
        var result = await _imagenRepository.DeleteImagenAsync(imagen, vehiculo.AlbumId, ct);
        
        if(result)
            return Result.Failure<VehiculoResponseDto, DomainError>(ConflictError.Business("No se pudo eliminar la imagen al vehiculo"));
        
        return Result.Success<VehiculoResponseDto, DomainError>(vehiculo.ToResponseDto());
    }
    
}
