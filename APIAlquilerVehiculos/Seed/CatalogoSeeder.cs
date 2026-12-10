using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Validators.ValueGenerators;
using Microsoft.EntityFrameworkCore;

public static class CatalogoSeeder
{
    /// <summary>
    /// Inserta las marcas por defecto si todavía no existen.
    /// </summary>
    public static async Task SeedMarcasAsync(
        IServiceProvider services,
        ILogger logger)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await EnsureMarcasExistAsync(db, logger);
    }

    /// <summary>
    /// Comprueba qué marcas existen e inserta las que faltan.
    /// </summary>
    private static async Task EnsureMarcasExistAsync(
        AppDbContext db,
        ILogger logger)
    {
        var marcasSeed = new List<Marca>
        {
            new()
            {
                Nombre = "Toyota",
                Wb = "https://www.toyota.es",
                Pais = "Japón",
                Activo = true
            },
            new()
            {
                Nombre = "BMW",
                Wb = "https://www.bmw.es",
                Pais = "Alemania",
                Activo = true
            },
            new()
            {
                Nombre = "Mercedes-Benz",
                Wb = "https://www.mercedes-benz.es",
                Pais = "Alemania",
                Activo = true
            },
            new()
            {
                Nombre = "Volkswagen",
                Wb = "https://www.volkswagen.es",
                Pais = "Alemania",
                Activo = true
            },
            new()
            {
                Nombre = "Audi",
                Wb = "https://www.audi.es",
                Pais = "Alemania",
                Activo = true
            },
            new()
            {
                Nombre = "Ford",
                Wb = "https://www.ford.es",
                Pais = "Estados Unidos",
                Activo = true
            },
            new()
            {
                Nombre = "Renault",
                Wb = "https://www.renault.es",
                Pais = "Francia",
                Activo = true
            },
            new()
            {
                Nombre = "Peugeot",
                Wb = "https://www.peugeot.es",
                Pais = "Francia",
                Activo = true
            },
            new()
            {
                Nombre = "Hyundai",
                Wb = "https://www.hyundai.com/es",
                Pais = "Corea del Sur",
                Activo = true
            },
            new()
            {
                Nombre = "Kia",
                Wb = "https://www.kia.com/es",
                Pais = "Corea del Sur",
                Activo = true
            },
            new()
            {
                Nombre = "SEAT",
                Wb = "https://www.seat.es",
                Pais = "España",
                Activo = true
            },
            new()
            {
                Nombre = "Škoda",
                Wb = "https://www.skoda.es",
                Pais = "República Checa",
                Activo = true
            },
            new()
            {
                Nombre = "Volvo",
                Wb = "https://www.volvocars.com/es",
                Pais = "Suecia",
                Activo = true
            },
            new()
            {
                Nombre = "Nissan",
                Wb = "https://www.nissan.es",
                Pais = "Japón",
                Activo = true
            },
            new()
            {
                Nombre = "Honda",
                Wb = "https://www.honda.es",
                Pais = "Japón",
                Activo = true
            },
            new()
            {
                Nombre = "Jeep",
                Wb = "https://www.jeep.es",
                Pais = "Estados Unidos",
                Activo = true
            },
            new()
            {
                Nombre = "MINI",
                Wb = "https://www.mini.es",
                Pais = "Reino Unido",
                Activo = true
            }
        };

        var nombresExistentes = await db.Marcas
            .Select(m => m.Nombre)
            .ToListAsync();

        var nombres = nombresExistentes
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var marcasNuevas = marcasSeed
            .Where(m => !nombres.Contains(m.Nombre))
            .ToList();

        if (marcasNuevas.Count == 0)
        {
            logger.LogInformation("Todas las marcas seed ya existen.");
            return;
        }

        var ahora = DateTime.UtcNow;

        marcasNuevas.ForEach(m => m.CreatedAt = ahora);

        await db.Marcas.AddRangeAsync(marcasNuevas);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Se han creado {Cantidad} marcas seed.",
            marcasNuevas.Count);
    }

    /// <summary>
    /// Inserta los vehículos por defecto si todavía no existen.
    /// </summary>
    public static async Task SeedVehiculosAsync(
        IServiceProvider services,
        ILogger logger,
        long concesionarioId)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await EnsureVehiculosExistAsync(db, logger, concesionarioId);
    }

    /// <summary>
    /// Comprueba qué vehículos existen e inserta los que faltan.
    /// </summary>
    private static async Task EnsureVehiculosExistAsync(
        AppDbContext db,
        ILogger logger,
        long concesionarioId)
    {
        // Obtener las marcas existentes
        var marcas = await db.Marcas
            .ToDictionaryAsync(m => m.Nombre, m => m.Id);

        // Obtener las matrículas existentes
        var matriculasExistentes = await db.Vehiculos
            .Select(v => v.Matricula)
            .ToListAsync();

        var matriculas = matriculasExistentes
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var ahora = DateTime.UtcNow;

        // Crear los vehículos de ejemplo junto con sus álbumes
        var vehiculosSeed = new List<(string Marca, Vehiculo Vehiculo)>
        {
            (
                "Toyota",
                new Vehiculo
                {
                    Id = "18OWq5Pj9g2",
                    Matricula = "1234BCD",
                    Modelo = "Corolla",
                    Acriss = "ILAH",
                    categoria = CategoriaEnum.Sedan,
                    precioPorDia = 45m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Hibrido,
                    Maletero = 470,
                    NumeroPlazas = 5,
                    Autonomia = 800,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Renault",
                new Vehiculo
                {
                    Matricula = "2345BCD",
                    Modelo = "Megane",
                    Acriss = "CDMD",
                    categoria = CategoriaEnum.Hatchback,
                    precioPorDia = 35m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 384,
                    NumeroPlazas = 5,
                    Autonomia = 900,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-3),
                    Activo = true
                }
            ),
            (
                "Nissan",
                new Vehiculo
                {
                    Matricula = "3456BCD",
                    Modelo = "Ariya",
                    Acriss = "IFAE",
                    categoria = CategoriaEnum.Suv,
                    precioPorDia = 65m,
                    Color = "Negro",
                    Combustible = CombustibleEnum.Electrico,
                    Maletero = 466,
                    NumeroPlazas = 5,
                    Autonomia = 500,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Jeep",
                new Vehiculo
                {
                    Matricula = "4567BCD",
                    Modelo = "Wrangler",
                    Acriss = "FJBD",
                    categoria = CategoriaEnum.Todoterreno,
                    precioPorDia = 85m,
                    Color = "Verde",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 533,
                    NumeroPlazas = 5,
                    Autonomia = 750,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Volkswagen",
                new Vehiculo
                {
                    Matricula = "5678BCD",
                    Modelo = "Passat Variant",
                    Acriss = "IWMD",
                    categoria = CategoriaEnum.Familiar,
                    precioPorDia = 55m,
                    Color = "Azul",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 650,
                    NumeroPlazas = 5,
                    Autonomia = 1000,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-4),
                    Activo = true
                }
            ),
            (
                "BMW",
                new Vehiculo
                {
                    Matricula = "6789BCD",
                    Modelo = "Serie 4",
                    Acriss = "PEAV",
                    categoria = CategoriaEnum.Coupe,
                    precioPorDia = 90m,
                    Color = "Negro",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 440,
                    NumeroPlazas = 4,
                    Autonomia = 700,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "MINI",
                new Vehiculo
                {
                    Matricula = "7890BCD",
                    Modelo = "Cabrio",
                    Acriss = "MTAV",
                    categoria = CategoriaEnum.Descapotable,
                    precioPorDia = 75m,
                    Color = "Rojo",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 215,
                    NumeroPlazas = 4,
                    Autonomia = 650,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-3),
                    Activo = true
                }
            ),
            (
                "Renault",
                new Vehiculo
                {
                    Matricula = "8901BCD",
                    Modelo = "Grand Scenic",
                    Acriss = "IMMD",
                    categoria = CategoriaEnum.Monovolumen,
                    precioPorDia = 60m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 718,
                    NumeroPlazas = 7,
                    Autonomia = 950,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Ford",
                new Vehiculo
                {
                    Matricula = "9012BCD",
                    Modelo = "Transit",
                    Acriss = "FKMD",
                    categoria = CategoriaEnum.Furgoneta,
                    precioPorDia = 70m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 3000,
                    NumeroPlazas = 3,
                    Autonomia = 850,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Toyota",
                new Vehiculo
                {
                    Matricula = "1122DFG",
                    Modelo = "Yaris",
                    Acriss = "EDAH",
                    categoria = CategoriaEnum.Hatchback,
                    precioPorDia = 38m,
                    Color = "Rojo",
                    Combustible = CombustibleEnum.Hibrido,
                    Maletero = 286,
                    NumeroPlazas = 5,
                    Autonomia = 900,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Toyota",
                new Vehiculo
                {
                    Matricula = "2233FGH",
                    Modelo = "RAV4",
                    Acriss = "IFAH",
                    categoria = CategoriaEnum.Suv,
                    precioPorDia = 68m,
                    Color = "Azul",
                    Combustible = CombustibleEnum.Hibrido,
                    Maletero = 580,
                    NumeroPlazas = 5,
                    Autonomia = 1000,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Toyota",
                new Vehiculo
                {
                    Matricula = "3344GHJ",
                    Modelo = "Hilux",
                    Acriss = "IPBD",
                    categoria = CategoriaEnum.PickUpp,
                    precioPorDia = 80m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 1000,
                    NumeroPlazas = 5,
                    Autonomia = 900,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-3),
                    Activo = true
                }
            ),
            (
                "SEAT",
                new Vehiculo
                {
                    Matricula = "4455HJK",
                    Modelo = "León",
                    Acriss = "CDMV",
                    categoria = CategoriaEnum.Hatchback,
                    precioPorDia = 42m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 380,
                    NumeroPlazas = 5,
                    Autonomia = 850,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "SEAT",
                new Vehiculo
                {
                    Matricula = "5566JKL",
                    Modelo = "Ateca",
                    Acriss = "IFMV",
                    categoria = CategoriaEnum.Suv,
                    precioPorDia = 55m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 510,
                    NumeroPlazas = 5,
                    Autonomia = 800,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-4),
                    Activo = true
                }
            ),
            (
                "Volkswagen",
                new Vehiculo
                {
                    Matricula = "6677KLM",
                    Modelo = "Golf",
                    Acriss = "CDMV",
                    categoria = CategoriaEnum.Hatchback,
                    precioPorDia = 45m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 381,
                    NumeroPlazas = 5,
                    Autonomia = 850,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Audi",
                new Vehiculo
                {
                    Matricula = "7788LMN",
                    Modelo = "A4",
                    Acriss = "PLAD",
                    categoria = CategoriaEnum.Sedan,
                    precioPorDia = 75m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 460,
                    NumeroPlazas = 5,
                    Autonomia = 1000,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-3),
                    Activo = true
                }
            ),
            (
                "Audi",
                new Vehiculo
                {
                    Matricula = "8899MNP",
                    Modelo = "TT",
                    Acriss = "PEAV",
                    categoria = CategoriaEnum.Coupe,
                    precioPorDia = 95m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 305,
                    NumeroPlazas = 4,
                    Autonomia = 750,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "BMW",
                new Vehiculo
                {
                    Matricula = "9900NPR",
                    Modelo = "Z4",
                    Acriss = "PTAV",
                    categoria = CategoriaEnum.Descapotable,
                    precioPorDia = 110m,
                    Color = "Azul",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 281,
                    NumeroPlazas = 2,
                    Autonomia = 700,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Mercedes-Benz",
                new Vehiculo
                {
                    Matricula = "1357PRS",
                    Modelo = "Clase C",
                    Acriss = "PLAV",
                    categoria = CategoriaEnum.Sedan,
                    precioPorDia = 85m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 455,
                    NumeroPlazas = 5,
                    Autonomia = 900,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Mercedes-Benz",
                new Vehiculo
                {
                    Matricula = "2468RST",
                    Modelo = "Clase V",
                    Acriss = "LMAD",
                    categoria = CategoriaEnum.Monovolumen,
                    precioPorDia = 115m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 1030,
                    NumeroPlazas = 7,
                    Autonomia = 850,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-3),
                    Activo = true
                }
            ),
            (
                "Ford",
                new Vehiculo
                {
                    Matricula = "3579STV",
                    Modelo = "Mustang",
                    Acriss = "LSAV",
                    categoria = CategoriaEnum.Deportivo,
                    precioPorDia = 140m,
                    Color = "Azul",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 408,
                    NumeroPlazas = 4,
                    Autonomia = 550,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Ford",
                new Vehiculo
                {
                    Matricula = "4680TVW",
                    Modelo = "Ranger",
                    Acriss = "FPBD",
                    categoria = CategoriaEnum.PickUpp,
                    precioPorDia = 85m,
                    Color = "Naranja",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 1200,
                    NumeroPlazas = 5,
                    Autonomia = 850,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Peugeot",
                new Vehiculo
                {
                    Matricula = "5791VWX",
                    Modelo = "208",
                    Acriss = "EDAV",
                    categoria = CategoriaEnum.Hatchback,
                    precioPorDia = 36m,
                    Color = "Amarillo",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 311,
                    NumeroPlazas = 5,
                    Autonomia = 800,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-4),
                    Activo = true
                }
            ),
            (
                "Hyundai",
                new Vehiculo
                {
                    Matricula = "6802WXY",
                    Modelo = "Tucson",
                    Acriss = "IFAH",
                    categoria = CategoriaEnum.Suv,
                    precioPorDia = 62m,
                    Color = "Marrón",
                    Combustible = CombustibleEnum.Hibrido,
                    Maletero = 558,
                    NumeroPlazas = 5,
                    Autonomia = 850,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Hyundai",
                new Vehiculo
                {
                    Matricula = "7913XYZ",
                    Modelo = "Ioniq 5",
                    Acriss = "PFAE",
                    categoria = CategoriaEnum.Suv,
                    precioPorDia = 72m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Electrico,
                    Maletero = 527,
                    NumeroPlazas = 5,
                    Autonomia = 480,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Kia",
                new Vehiculo
                {
                    Matricula = "8024BCF",
                    Modelo = "Sportage",
                    Acriss = "IFAV",
                    categoria = CategoriaEnum.Suv,
                    precioPorDia = 60m,
                    Color = "Blanco",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 587,
                    NumeroPlazas = 5,
                    Autonomia = 800,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            ),
            (
                "Škoda",
                new Vehiculo
                {
                    Matricula = "9135CDG",
                    Modelo = "Octavia Combi",
                    Acriss = "IWMD",
                    categoria = CategoriaEnum.Familiar,
                    precioPorDia = 50m,
                    Color = "Rojo",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 640,
                    NumeroPlazas = 5,
                    Autonomia = 1050,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-3),
                    Activo = true
                }
            ),
            (
                "Volvo",
                new Vehiculo
                {
                    Matricula = "1246DFH",
                    Modelo = "V60",
                    Acriss = "PWAD",
                    categoria = CategoriaEnum.Familiar,
                    precioPorDia = 70m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Diesel,
                    Maletero = 529,
                    NumeroPlazas = 5,
                    Autonomia = 1000,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-2),
                    Activo = true
                }
            ),
            (
                "Honda",
                new Vehiculo
                {
                    Matricula = "2357FGJ",
                    Modelo = "Civic",
                    Acriss = "CLAV",
                    categoria = CategoriaEnum.Sedan,
                    precioPorDia = 48m,
                    Color = "Gris",
                    Combustible = CombustibleEnum.Gasolina,
                    Maletero = 420,
                    NumeroPlazas = 5,
                    Autonomia = 750,
                    Estado = EstadoEnum.Disponible,
                    UltimaRevision = ahora.AddMonths(-1),
                    Activo = true
                }
            )
        };

        var vehiculosNuevos = new List<Vehiculo>();

        // Comprobar qué vehículos faltan
        foreach (var (nombreMarca, vehiculo) in vehiculosSeed)
        {
            if (matriculas.Contains(vehiculo.Matricula))
                continue;

            if (!marcas.TryGetValue(nombreMarca, out var marcaId))
            {
                logger.LogWarning(
                    "No se ha encontrado la marca {Marca}. No se insertará el vehículo {Modelo}.",
                    nombreMarca,
                    vehiculo.Modelo);

                continue;
            }

            vehiculo.MarcaId = marcaId;
            vehiculo.Concesionario_id = concesionarioId;
            vehiculo.CreatedAt = ahora;

            // Cada vehículo seed tiene su propio álbum con la foto que ya está en wwwroot/seed/vehiculos.
            // No se copia ningún archivo: la imagen solo guarda la ruta pública del que ya existe.
            vehiculo.Album = CrearAlbumSeed(vehiculo.Matricula, ahora);

            vehiculosNuevos.Add(vehiculo);
        }

        if (vehiculosNuevos.Count == 0)
        {
            logger.LogInformation("Todos los vehículos seed ya existen.");
        }
        else
        {
            // Guardar vehículos junto con sus álbumes e imágenes (EF inserta las tres tablas)
            await db.Vehiculos.AddRangeAsync(vehiculosNuevos);
            await db.SaveChangesAsync();

            logger.LogInformation(
                "Se han creado {Cantidad} vehículos seed.",
                vehiculosNuevos.Count);
        }

        // Los vehículos seed que ya estaban en la BD de antes no pasan por el bucle anterior:
        // nos aseguramos de que su álbum también tenga la foto.
        await EnsureImagenesSeedAsync(
            db,
            logger,
            vehiculosSeed.Select(s => s.Vehiculo.Matricula).ToList());
    }

    /// <summary>
    /// Añade la imagen seed a los vehículos seed que ya existían en la BD y no la tienen.
    /// Solo inserta filas en la tabla Imagenes; no copia ni toca ningún archivo.
    /// </summary>
    private static async Task EnsureImagenesSeedAsync(
        AppDbContext db,
        ILogger logger,
        List<string> matriculasSeed)
    {
        var vehiculos = await db.Vehiculos
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .Where(v => matriculasSeed.Contains(v.Matricula))
            .ToListAsync();

        var ahora = DateTime.UtcNow;
        var imagenesNuevas = 0;

        foreach (var vehiculo in vehiculos)
        {
            var imagen = CrearImagenSeed(vehiculo.Matricula, ahora);

            // Si el álbum ya tiene esa foto, no la duplicamos
            if (vehiculo.Album.Imagenes.Any(i => i.FileName == imagen.FileName))
                continue;

            vehiculo.Album.Imagenes.Add(imagen);
            imagenesNuevas++;
        }

        if (imagenesNuevas == 0)
            return;

        await db.SaveChangesAsync();

        logger.LogInformation(
            "Se han añadido {Cantidad} imágenes seed a vehículos que ya existían.",
            imagenesNuevas);
    }


    /// <summary>
    /// Inserta las pólizas por defecto si todavía no existen.
    /// </summary>
    public static async Task SeedPolizasAsync(
        IServiceProvider services,
        ILogger logger)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await EnsurePolizasExistAsync(db, logger);
    }

    /// <summary>
    /// Comprueba qué pólizas existen e inserta las que faltan.
    /// </summary>
    private static async Task EnsurePolizasExistAsync(
        AppDbContext db,
        ILogger logger)
    {
        var polizasSeed = new List<Poliza>
        {
            new()
            {
                Nombre = "Básica",
                Descripcion = "Póliza básica obligatoria incluida en todas las reservas.",
                IncrementoDiario = 0m,
                Activa = true
            },
            new()
            {
                Nombre = "Terceros ampliado",
                Descripcion = "Cobertura ampliada frente a daños a terceros, robo e incendio.",
                IncrementoDiario = 5m,
                Activa = true
            },
            new()
            {
                Nombre = "Franquicia reducida",
                Descripcion = "Cobertura que reduce el importe de la franquicia en caso de siniestro.",
                IncrementoDiario = 10m,
                Activa = true
            },
            new()
            {
                Nombre = "Todo riesgo",
                Descripcion = "Cobertura ampliada que protege frente a daños propios del vehículo.",
                IncrementoDiario = 18m,
                Activa = true
            }
        };

        // Incluimos también las pólizas inactivas para evitar duplicados.
        var nombresExistentes = await db.Polizas
            .IgnoreQueryFilters()
            .Select(p => p.Nombre)
            .ToListAsync();

        var nombres = nombresExistentes
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var polizasNuevas = polizasSeed
            .Where(p => !nombres.Contains(p.Nombre))
            .ToList();

        if (polizasNuevas.Count == 0)
        {
            logger.LogInformation("Todas las pólizas seed ya existen.");
            return;
        }

        await db.Polizas.AddRangeAsync(polizasNuevas);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Se han creado {Cantidad} pólizas seed.",
            polizasNuevas.Count);
    }

    /// <summary>
    /// Carpeta pública (dentro de wwwroot) donde están las fotos de los vehículos seed.
    /// Está fuera de "uploads" para que InitializeStorage no la vacíe al arrancar en desarrollo.
    /// </summary>
    private const string CarpetaImagenesSeed = "/seed/vehiculos";

    /// <summary>
    /// Crea el álbum seed de un vehículo con su imagen ya incluida.
    /// </summary>
    /// <param name="matricula">Matrícula del vehículo; da nombre al archivo de la foto.</param>
    /// <param name="ahora">Fecha de creación común a todo el seed.</param>
    private static Album CrearAlbumSeed(string matricula, DateTime ahora)
    {
        return new Album
        {
            Active = true,
            CreatedAt = ahora,
            UpdatedAt = ahora,
            Imagenes = new List<Imagen>
            {
                CrearImagenSeed(matricula, ahora)
            }
        };
    }

    /// <summary>
    /// Crea el registro de la foto seed de un vehículo.
    /// FileName apunta al archivo existente wwwroot/seed/vehiculos/{matricula}.jpg,
    /// que UseStaticFiles sirve en la URL /seed/vehiculos/{matricula}.jpg.
    /// </summary>
    private static Imagen CrearImagenSeed(string matricula, DateTime ahora)
    {
        return new Imagen
        {
            FileName = $"{CarpetaImagenesSeed}/{matricula}.jpg",
            Active = true,
            CreatedAt = ahora,
            UpdatedAt = ahora
        };
    }

    /// <summary>
    /// Inserta los extras por defecto si todavía no existen.
    /// </summary>
    public static async Task SeedExtrasAsync(IServiceProvider services, ILogger logger)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await EnsureExtrasExistAsync(db, logger);
    }

    /// <summary>
    /// Comprueba qué extras existen e inserta los que faltan.
    /// </summary>
    private static async Task EnsureExtrasExistAsync(AppDbContext db, ILogger logger)
    {
        var extrasSeed = new List<Extra>
        {
            new()
            {
                Nombre = "GPS",
                Descripcion = "Servicio de navegación GPS durante el alquiler.",
                Precio = 5m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            },
            new()
            {
                Nombre = "Silla infantil",
                Descripcion = "Silla de seguridad infantil para el vehículo.",
                Precio = 7m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            },
            new()
            {
                Nombre = "Conductor adicional",
                Descripcion = "Permite añadir un conductor adicional a la reserva.",
                Precio = 8m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            },
            new()
            {
                Nombre = "WiFi portátil",
                Descripcion = "Dispositivo WiFi portátil para disponer de conexión durante el viaje.",
                Precio = 6m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            }
        };

        // Obtenemos todos los nombres, incluidos los extras inactivos
        var nombresExistentes = await db.Set<Extra>()
            .IgnoreQueryFilters()
            .Select(e => e.Nombre)
            .ToListAsync();

        var nombres = nombresExistentes
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Filtramos los extras que todavía no existen
        var extrasNuevos = extrasSeed
            .Where(e => !nombres.Contains(e.Nombre))
            .ToList();

        if (extrasNuevos.Count == 0)
        {
            logger.LogInformation("Todos los extras seed ya existen.");
            return;
        }

        // Insertamos los nuevos extras
        await db.Set<Extra>().AddRangeAsync(extrasNuevos);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Se han creado {Cantidad} extras seed.",
            extrasNuevos.Count);
    }

    /// <summary>
    /// Inserta los recargos por defecto si todavía no existen.
    /// </summary>
    public static async Task SeedRecargosAsync(IServiceProvider services, ILogger logger)
    {
        var db = services.GetRequiredService<AppDbContext>();

        await EnsureRecargosExistAsync(db, logger);
    }

    /// <summary>
    /// Comprueba qué recargos existen e inserta los que faltan.
    /// </summary>
    private static async Task EnsureRecargosExistAsync(AppDbContext db, ILogger logger)
    {
        var recargosSeed = new List<Recargo>
        {
            new()
            {
                Nombre = "Conductor joven",
                Descripcion = "Recargo diario aplicado a conductores menores de 25 años.",
                Importe = 12m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            },
            new()
            {
                Nombre = "Conductor novel",
                Descripcion = "Recargo aplicado a conductores con poca antigüedad en el permiso de conducir.",
                Importe = 10m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            }
        };

        // Obtenemos todos los nombres, incluidos los recargos inactivos
        var nombresExistentes = await db.Set<Recargo>()
            .IgnoreQueryFilters()
            .Select(r => r.Nombre)
            .ToListAsync();

        var nombres = nombresExistentes
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Filtramos los recargos que todavía no existen
        var recargosNuevos = recargosSeed
            .Where(r => !nombres.Contains(r.Nombre))
            .ToList();

        if (recargosNuevos.Count == 0)
        {
            logger.LogInformation("Todos los recargos seed ya existen.");
            return;
        }

        // Insertamos los nuevos recargos
        await db.Set<Recargo>().AddRangeAsync(recargosNuevos);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Se han creado {Cantidad} recargos seed.",
            recargosNuevos.Count);
    }
}