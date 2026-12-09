using System.Net;
using APIAlquilerVehiculos.Errors.Common;
using CSharpFunctionalExtensions;

namespace APIAlquilerVehiculos.storage;

/// <summary>
/// Implementación concreta del servicio de almacenamiento de archivos utilizando el sistema de archivos local del servidor.
/// </summary>
public class FileSystemStorageService : IStorageService
{
    private readonly string _rootPath;
    private readonly string _uploadPath;
    private readonly long _maxFileSize;
    private readonly string[] _allowedExtensions;
    private readonly string[] _allowedContentTypes;
    private readonly ILogger<FileSystemStorageService> _logger;
    
    /// <summary>
    /// Inicializa una nueva instancia de <see cref="FileSystemStorageService"/> configurando rutas, límites y validaciones desde la configuración.
    /// </summary>
    public FileSystemStorageService(IConfiguration configuration, ILogger<FileSystemStorageService> logger, IWebHostEnvironment env)
    {
        _logger = logger;

        _uploadPath = configuration["Storage:UploadPath"] ?? "uploads";
        _maxFileSize = configuration.GetValue<long>("Storage:MaxFileSize", 5 * 1024 * 1024);
        _allowedExtensions = configuration.GetSection("Storage:AllowedExtensions").Get<string[]>() ?? new[] { ".jpg", ".jpeg", ".png", ".gif" };
        _allowedContentTypes = configuration.GetSection("Storage:AllowedContentTypes").Get<string[]>() ?? new[] { "image/jpeg", "image/png", "image/gif" };

        var webRoot = env.WebRootPath ?? env.ContentRootPath;
        _rootPath = System.IO.Path.Combine(webRoot, _uploadPath);

        if (!Directory.Exists(_rootPath))
            Directory.CreateDirectory(_rootPath);

        _logger.LogInformation("Storage service inicializado en: {Path}", _rootPath);
    }

    /// <summary>
    /// Genera un nombre de archivo único y sanitizado para evitar colisiones y caracteres inválidos en el servidor.
    /// </summary>
    private static string GenerateUniqueFileName(string originalFilename)
    {
        var extension = System.IO.Path.GetExtension(originalFilename).ToLowerInvariant();
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
        var uniqueId = Guid.NewGuid().ToString("N");
        var sanitizedName = System.IO.Path.GetFileNameWithoutExtension(originalFilename)
            .Replace(" ", "_")
            .Replace("-", "_");
        return $"{sanitizedName}_{timestamp}_{uniqueId}{extension}";
    }

    /// <summary>
    /// Valida que el archivo cumpla con los requisitos de tamaño, extensión, tipo de contenido y seguridad en el nombre.
    /// </summary>
    private UnitResult<DomainError> ValidateFile(IFormFile file)
    {
        if(file is null or { Length: 0 })
            return UnitResult.Failure<DomainError>(new DomainError("Archivo no proporcionado o vacío.", HttpStatusCode.BadRequest));
        
        if(file.Length > _maxFileSize)
            return UnitResult.Failure<DomainError>(new DomainError($"El archivo excede el tamaño máximo permitido de {_maxFileSize} bytes.", HttpStatusCode.BadRequest));

        var extension = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
        if(!_allowedExtensions.Contains(extension))
            return UnitResult.Failure<DomainError>(new DomainError($"Extensión de archivo no permitida. Permitidas: {string.Join(", ", _allowedExtensions)}", HttpStatusCode.BadRequest));

        var contentType = file.ContentType?.ToLowerInvariant();
        if (contentType is null || !_allowedContentTypes.Any(ct => contentType.Contains(ct.Split('/')[1])))
            return UnitResult.Failure<DomainError>(StorageError.TipoContenidoNoPermitido());

        var filename = System.IO.Path.GetFileName(file.FileName);
        if (filename.Contains("..") || filename.Contains('/') || filename.Contains('\\'))
            return UnitResult.Failure<DomainError>(StorageError.NombreArchivoInvalido());

        return UnitResult.Success<DomainError>();
    }

    /// <summary>
    /// Guarda un archivo de forma asíncrona en una subcarpeta específica del servidor tras validar sus restricciones.
    /// </summary>
    /// <returns>Un resultado que contiene la ruta relativa del archivo guardado o un <see cref="DomainError"/> si falla.</returns>
    public Task<Result<String, DomainError>> SaveFileAsync(IFormFile file, string folder)
    {
        var validation  = ValidateFile(file);
        if(validation.IsFailure)
            return Task.FromResult(Result.Failure<String, DomainError>(validation.Error));
        
        try
        {
            var filename = GenerateUniqueFileName(file.FileName);
            var folderPath = System.IO.Path.Combine(_rootPath, folder);
            Directory.CreateDirectory(folderPath);

            var filePath = System.IO.Path.Combine(folderPath, filename);
            var relatePath = GetRelativePath(filename, folder);

            using var stream = new FileStream(filePath, FileMode.Create);
            file.CopyTo(stream);

            return Task.FromResult(Result.Success<String, DomainError>(relatePath));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error guardando archivo");
            return Task.FromResult(Result.Failure<string, DomainError>(StorageError.ErrorGuardando()));
        }
    }

    public async Task<Result<string, DomainError>> SaveBytesAsync(
        byte[] content,
        string filename,
        string folder)
    {
        if (content is null || content.Length == 0)
            return Result.Failure<string, DomainError>(
                new DomainError("El archivo está vacío.", HttpStatusCode.BadRequest));

        if (content.Length > _maxFileSize)
            return Result.Failure<string, DomainError>(
                new DomainError("El archivo supera el tamaño máximo permitido.", HttpStatusCode.BadRequest));

        if (string.IsNullOrWhiteSpace(filename) ||
            System.IO.Path.GetExtension(filename).ToLowerInvariant() != ".pdf")
            return Result.Failure<string, DomainError>(
                new DomainError("Solo se permiten archivos PDF.", HttpStatusCode.BadRequest));

        try
        {
            var safeFilename = System.IO.Path.GetFileName(filename);

            var folderPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(_rootPath, folder));
            Directory.CreateDirectory(folderPath);

            var filePath = System.IO.Path.GetFullPath(System.IO.Path.Combine(folderPath, safeFilename));

            // Comprobamos que el archivo pertenece a la carpeta de destino.
            if (!filePath.StartsWith(
                    folderPath + System.IO.Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<string, DomainError>(
                    new DomainError("Ruta de archivo no válida.", HttpStatusCode.BadRequest));
            }

            // Si existe, se sobrescribe. Si no existe, se crea.
            await File.WriteAllBytesAsync(filePath, content);

            var relativePath = GetRelativePath(safeFilename, folder);

            _logger.LogInformation(
                "Archivo PDF guardado o actualizado: {FilePath}",
                relativePath);

            return Result.Success<string, DomainError>(relativePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error guardando archivo PDF");

            return Result.Failure<string, DomainError>(StorageError.ErrorGuardando());
        }
    }

    /// <summary>
    /// Elimina un archivo físico del servidor de forma segura basándose en su nombre o ruta relativa.
    /// </summary>
    public Task<Result<bool, DomainError>> DeleteFileAsync(string filename)
    {
        if (string.IsNullOrEmpty(filename))
            return Task.FromResult(Result.Success<bool, DomainError>(true));

        try
        {
            var cleanPath = filename.TrimStart('/', '\\');

            if(cleanPath.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase) ||
                cleanPath.StartsWith("uploads\\", StringComparison.OrdinalIgnoreCase))
            {
                cleanPath = cleanPath.Substring("uploads/".Length);
            }
            var fullPath = GetFullPath(cleanPath);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                _logger.LogInformation("Archivo eliminado: {Filename}", filename);
            }
            else
            {
                _logger.LogInformation("Archivo no se pudo eliminar: {Filename}", filename);
            }
            return Task.FromResult(Result.Success<bool, DomainError>(true));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error eliminando archivo {Filename}", filename);
            return Task.FromResult(Result.Failure<bool, DomainError>(StorageError.ErrorEliminando()));
        }
    }

    /// <summary>
    /// Comprueba si un archivo existe físicamente en el disco.
    /// </summary>
    public bool FileExists(string filename)
    {
        if (string.IsNullOrEmpty(filename)) return false;
        return File.Exists(GetFullPath(filename));
    }

    /// <summary>
    /// Resuelve la ruta absoluta en disco a partir de un nombre de archivo o ruta relativa almacenada.
    /// </summary>
    public string GetFullPath(string filename)
    {
        if (System.IO.Path.IsPathRooted(filename)) return filename;
        var prefix = $"/{_uploadPath}/";
        if (filename.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            filename = filename[prefix.Length..];
        return System.IO.Path.Combine(_rootPath, filename);
    }

    public async Task<Result<byte[], DomainError>> ReadBytesAsync(
        string filename,
        string folder)
    {
        if (string.IsNullOrWhiteSpace(filename))
            return Result.Failure<byte[], DomainError>(
                new DomainError("Nombre de archivo no válido.", HttpStatusCode.BadRequest));

        if (System.IO.Path.GetExtension(filename).ToLowerInvariant() != ".pdf")
            return Result.Failure<byte[], DomainError>(
                new DomainError("Solo se permiten archivos PDF.", HttpStatusCode.BadRequest));

        try
        {
            var safeFilename = System.IO.Path.GetFileName(filename);

            var folderPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(_rootPath, folder));
            var filePath = System.IO.Path.GetFullPath(System.IO.Path.Combine(folderPath, safeFilename));

            if (!filePath.StartsWith(
                    folderPath + System.IO.Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<byte[], DomainError>(
                    new DomainError("Ruta de archivo no válida.", HttpStatusCode.BadRequest));
            }

            if (!File.Exists(filePath))
                return Result.Failure<byte[], DomainError>(
                    new DomainError("La factura no existe.", HttpStatusCode.NotFound));

            var content = await File.ReadAllBytesAsync(filePath);

            return Result.Success<byte[], DomainError>(content);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leyendo archivo PDF");

            return Result.Failure<byte[], DomainError>(
                StorageError.ErrorGuardando());
        }
    }

    /// <summary>
    /// Construye la ruta web relativa para exponer el recurso públicamente.
    /// </summary>
    public string GetRelativePath(string filename, string folder = "productos")
    {
        return $"/{_uploadPath}/{folder}/{filename}";
    }
}