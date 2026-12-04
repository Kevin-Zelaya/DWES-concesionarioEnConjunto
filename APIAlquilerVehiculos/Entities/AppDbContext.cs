using APIAlquilerVehiculos.Entities.FluenApi;
using APIAlquilerVehiculos.Entities.FluentApi;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.Entities;

public class AppDbContext(DbContextOptions<AppDbContext> options)
	: IdentityDbContext<Usuario, IdentityRole<long>, long>(options)
{
    // Vehículos
	public DbSet<Vehiculo> Vehiculos {get; set;}
	public DbSet<Marca> Marcas { get; set; }
	public DbSet<Album> Albums { get; set; }
	
	public DbSet<Imagen> Imagenes { get; set; }

	// Reservas
	public DbSet<Reserva> Reservas {get; set;}
	public DbSet<LineaReserva> Lineas {get; set;}
	public DbSet<Poliza> Polizas {get; set;}
	public DbSet<Extra> Extras {get; set;}
	public DbSet<Recargo> Recargos {get; set;}
	public DbSet<Pago> Pagos { get; set; }
	// separar en otro archivo el fluent api
	
	//USUARIOS
	public DbSet<Cliente> Clientes {get; set;}
	public DbSet<Trabajador> Trabajadores {get; set;}
	public DbSet<Oficina> Oficinas { get; set; }
	
	// Taller
	public DbSet<Parte> Partes { get; set; }
	
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);
		
		modelBuilder.HasPostgresExtension("btree_gist");
		// COnfiguración de vehículo y sus relacionados
		VehiculoYRelacionadosConfig.EntityConfigure(modelBuilder);
		ReservaYRelacionadosConfigure.EntityConfigure(modelBuilder);
		UsuarioYRelacionadosConfig.EntityConfigure(modelBuilder);
		
		// Taller
		ParteConfig.EntityConfigure(modelBuilder);
		
		modelBuilder.Entity<Album>(entity =>
		{
			entity.HasKey(a => a.Id);
			entity.Property(a => a.Id).ValueGeneratedOnAdd();
			entity.Property(a => a.Active).HasDefaultValue(true);

			entity.HasMany(a => a.Imagenes);
		});
		
		modelBuilder.Entity<Imagen>(entity =>
		{
			entity.HasKey(a => a.Id);
			entity.Property(a => a.Id).ValueGeneratedOnAdd();
			entity.Property(a => a.Active).HasDefaultValue(true);
		});

		//TABLAS DE IDENTITY POR DEFECTO
		modelBuilder.Entity<IdentityUserClaim<long>>().ToTable("user_claims");
		modelBuilder.Entity<IdentityUserRole<long>>().ToTable("user_roles");
		modelBuilder.Entity<IdentityUserLogin<long>>().ToTable("user_logins");
		modelBuilder.Entity<IdentityUserToken<long>>().ToTable("user_tokens");
		modelBuilder.Entity<IdentityRoleClaim<long>>().ToTable("role_claims");
	}
}