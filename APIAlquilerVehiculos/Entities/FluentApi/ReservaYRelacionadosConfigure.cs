using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.ratings.models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

/// <summary>
/// Configura las entidades relacionadas con reservas, líneas de reserva, extras, pólizas, recargos y pagos.
/// </summary>
public class ReservaYRelacionadosConfigure
{
    /// <summary>
    /// Configura las propiedades, relaciones, restricciones e índices de las entidades mediante Fluent API.
    /// </summary>
    /// <param name="modelbuilder">Constructor del modelo de Entity Framework Core.</param>
    public static void EntityConfigure(ModelBuilder modelbuilder)
    {
        // ==========================================
        // RESERVAS
        // ==========================================

        modelbuilder.Entity<Reserva>(entity =>
        {
            // Clave primaria
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).ValueGeneratedOnAdd();

            // Código de referencia único generado automáticamente
            entity.HasIndex(r => r.CodigoRefencia).IsUnique();
            entity.Property(r => r.CodigoRefencia).HasValueGenerator<CodigoReferenciaGenerator>().ValueGeneratedOnAdd().HasMaxLength(6);

            // Relación con vehículo
            entity.HasOne(r => r.Vehiculo).WithMany().HasForeignKey(r => r.VehiculoId).OnDelete(DeleteBehavior.Restrict);

            // Relación con cliente
            entity.HasOne(r => r.Cliente).WithMany().HasForeignKey(r => r.ClienteId).OnDelete(DeleteBehavior.Restrict);

            // Relación con trabajador
            entity.HasOne<Trabajador>().WithMany().HasForeignKey(r => r.TrabajadorId).OnDelete(DeleteBehavior.Restrict);

            // Categoría de vehículo solicitada
            entity.Property(r => r.Categoria).IsRequired().HasConversion<string>();

            // Fechas de la reserva
            entity.Property(r => r.FechaCreacion).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP").HasColumnType("timestamp with time zone");
            entity.Property(r => r.FechaRecogida).IsRequired().HasColumnType("timestamp with time zone");
            entity.Property(r => r.FechaDevolucion).IsRequired().HasColumnType("timestamp with time zone");
            entity.Property(r => r.FechaExpiracionPago).IsRequired(false).HasColumnType("timestamp with time zone");

            // Estado de la reserva
            entity.Property(r => r.Estado).IsRequired().HasConversion<string>().HasDefaultValue(Estado.Pendiente);

            // Precio total
            entity.Property(r => r.PrecioTotal).IsRequired().HasPrecision(10, 2);

            // Notas opcionales
            entity.Property(r => r.Notas).IsRequired(false).HasMaxLength(500);

            // Relación uno a muchos con las líneas de reserva
            entity.HasMany(r => r.Lineas).WithOne(l => l.Reserva).HasForeignKey(l => l.ReservaId).IsRequired().OnDelete(DeleteBehavior.Cascade);

            // Control de concurrencia mediante RowVersion
            entity.Property(r => r.RowVersion).IsRowVersion();
        });

        // ==========================================
        // LÍNEAS DE RESERVA
        // ==========================================

        modelbuilder.Entity<LineaReserva>(entity =>
        {
            // Clave primaria
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Id).ValueGeneratedOnAdd();

            // Tipo de línea: póliza o extra
            entity.Property(l => l.Tipo).IsRequired().HasConversion<string>().HasMaxLength(50);
            entity.Property(l => l.TipoPrecio).IsRequired().HasConversion<string>();

            // Concepto descriptivo
            entity.Property(l => l.Concepto).IsRequired().HasMaxLength(250);
            entity.Property(l => l.Cantidad).IsRequired();

            // Importes económicos
            entity.Property(l => l.PrecioUnitario).IsRequired().HasPrecision(10, 2);
            entity.Property(l => l.Subtotal).IsRequired().HasPrecision(10, 2);

            // Índice para consultar las líneas de una reserva
            entity.HasIndex(l => l.ReservaId);
        });

        // ==========================================
        // EXTRAS
        // ==========================================

        modelbuilder.Entity<Extra>(entity =>
        {
            // Clave primaria
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();

            // Nombre y descripción
            entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(250);

            // Precio y tipo de precio
            entity.Property(e => e.Precio).IsRequired().HasPrecision(10, 2);
            entity.Property(e => e.TipoPrecio).IsRequired().HasConversion<string>();

            // Estado de actividad
            entity.Property(e => e.Activa).IsRequired().HasDefaultValue(true);
            entity.HasQueryFilter(e => e.Activa);

            // Índice para búsquedas por nombre
            entity.HasIndex(e => e.Nombre);
        });

        // ==========================================
        // PÓLIZAS
        // ==========================================

        modelbuilder.Entity<Poliza>(entity =>
        {
            // Clave primaria
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();

            // Nombre y descripción
            entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Descripcion).IsRequired().HasMaxLength(250);

            // Incremento diario
            entity.Property(e => e.IncrementoDiario).IsRequired().HasPrecision(10, 2);

            // Estado de actividad
            entity.Property(e => e.Activa).IsRequired().HasDefaultValue(true);
            entity.HasQueryFilter(e => e.Activa);

            // Índice para búsquedas por nombre
            entity.HasIndex(e => e.Nombre);
        });

        // ==========================================
        // RECARGOS
        // ==========================================

        modelbuilder.Entity<Recargo>(entity =>
        {
            // Clave primaria
            entity.HasKey(r => r.Id);

            // Nombre y descripción
            entity.Property(r => r.Nombre).IsRequired().HasMaxLength(100);
            entity.Property(r => r.Descripcion).IsRequired().HasMaxLength(250);

            // Tipo de precio
            entity.Property(r => r.TipoPrecio).IsRequired().HasConversion<string>().HasMaxLength(50);

            // Importe del recargo
            entity.Property(r => r.Importe).IsRequired().HasPrecision(10, 2);

            // Estado de actividad
            entity.Property(r => r.Activa).IsRequired().HasDefaultValue(true);
            entity.HasQueryFilter(r => r.Activa);

            // Índice para búsquedas por nombre
            entity.HasIndex(r => r.Nombre);
        });

        // ==========================================
        // PAGOS
        // ==========================================

        modelbuilder.Entity<Pago>(entity =>
        {
            // Clave primaria
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedOnAdd();

            // Relación muchos a uno con la reserva
            entity.HasOne(p => p.Reserva).WithMany(r => r.Pagos).HasForeignKey(p => p.ReservaId).IsRequired().OnDelete(DeleteBehavior.Restrict);

            // Importe y divisa
            entity.Property(p => p.Importe).IsRequired().HasPrecision(10, 2);
            entity.Property(p => p.Divisa).IsRequired().HasMaxLength(3).HasDefaultValue("EUR");

            // Estado y tipo de operación
            entity.Property(p => p.Estado).IsRequired().HasConversion<string>();
            entity.Property(p => p.TipoOperacion).IsRequired().HasConversion<string>().HasMaxLength(50);

            // Marca de tarjeta
            entity.Property(p => p.MarcaTarjeta).HasConversion<string>();

            // Fecha de la operación
            entity.Property(p => p.Fecha).IsRequired().HasColumnType("timestamp with time zone");

            // Información de la tarjeta
            entity.Property(p => p.UltimosCuatroDigitos).HasMaxLength(4);
            entity.Property(p => p.TarjetaCifrada);

            // Referencia de la pasarela
            entity.Property(p => p.ReferenciaPasarela).HasMaxLength(150);

            // Índice para consultar los pagos de una reserva
            entity.HasIndex(p => p.ReservaId);

        });
        // ==========================================
        // VALORACIONES
        // ==========================================

        modelbuilder.Entity<Valoracion>(builder =>
        {
            builder.HasKey(v => v.Id);

            builder.Property(v => v.Id)
                .ValueGeneratedOnAdd();

            builder.HasOne<Reserva>()
                .WithOne()
                .HasForeignKey<Valoracion>(v => v.ReservaId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}