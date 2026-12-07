using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Validators.ValueGenerators;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.Entities.FluenApi;

public static class VehiculoYRelacionadosConfig
{
    public static void EntityConfigure(ModelBuilder modelBuilder)
    {
        // ==========================================
        // VEHICULOS
        // ==========================================
        modelBuilder.Entity<Vehiculo>(entity =>
        {
            entity.HasKey(v => v.Id);

            entity.Property(v => v.Id)
                .HasValueGenerator<YoutubeIdValueGenerator>()
                .ValueGeneratedOnAdd()
                .HasMaxLength(11);

            entity.HasOne(v => v.Marca)
                .WithMany()
                .HasForeignKey(v => v.MarcaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(v => v.Matricula).IsUnique();

            entity.Property(v => v.Matricula).IsRequired();
            entity.Property(v => v.Acriss).IsRequired().HasMaxLength(4);
            entity.Property(v => v.categoria).IsRequired().HasConversion<string>();
            entity.Property(v => v.Color).IsRequired();

            entity.Property(v => v.Combustible)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            // Relación 1:1 Vehiculo - Album
            entity.HasOne(v => v.Album)
                .WithOne()
                .HasForeignKey<Vehiculo>(v => v.AlbumId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(v => v.AlbumId).IsRequired();

            entity.Property(v => v.Maletero).IsRequired();
            entity.Property(v => v.NumeroPlazas).IsRequired();
            entity.Property(v => v.Autonomia).IsRequired();

            entity.Property(v => v.CreatedAt).HasDefaultValue(null);
            entity.Property(v => v.UpdatedAt).HasDefaultValue(null);
            entity.Property(v => v.DeletedAt).HasDefaultValue(null);
            entity.Property(v => v.Activo).HasDefaultValue(true);

            entity.Property(v => v.Estado)
                .IsRequired()
                .HasConversion<string>()
                .HasDefaultValue(EstadoEnum.Disponible);

            entity.Property(v => v.UltimaRevision).IsRequired();
        });

        // ==========================================
        // MARCAS
        // ==========================================
        modelBuilder.Entity<Marca>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Id).ValueGeneratedOnAdd();

            entity.Property(m => m.Nombre).IsRequired();

            entity.Property(m => m.Wb).IsRequired();

            // Propiedades de Control
            entity.Property(m => m.Activo).IsRequired().HasDefaultValue(true);

            entity.Property(m => m.CreatedAt).HasDefaultValue(null);
            
            entity.Property(m => m.UpdatedAt).HasDefaultValue(null);

            entity.Property(m => m.DeletedAt).HasDefaultValue(null);
            
            // Índice para búsquedas por nombre
            entity.HasIndex(m => m.Nombre);

            // Filtro de baja lógica
            entity.HasQueryFilter(m => m.Activo);
        });

            // ==========================================
            // ALBUM
            // ==========================================
            modelBuilder.Entity<Album>(entity =>
            {
                entity.HasKey(a => a.Id);

                entity.Property(a => a.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(a => a.Active)
                    .HasDefaultValue(true);

                // Relación 1:N Album - Imagenes
                entity.HasMany(a => a.Imagenes)
                    .WithOne(i => i.Album)
                    .HasForeignKey(i => i.AlbumId)
                    .IsRequired()
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ==========================================
            // IMAGEN
            // ==========================================
            modelBuilder.Entity<Imagen>(entity =>
            {
                entity.HasKey(i => i.Id);

                entity.Property(i => i.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(i => i.FileName)
                    .IsRequired();

                entity.Property(i => i.Active)
                    .HasDefaultValue(true);
            });
    }
}