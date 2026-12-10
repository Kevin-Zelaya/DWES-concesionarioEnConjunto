using System.Diagnostics.CodeAnalysis;
using Microsoft.OpenApi;

[ExcludeFromCodeCoverage]
public static class SwaggerBuilderConfig
{
    public static void AddCustomSwagger(
        this WebApplicationBuilder builder
    )
    {
        builder.Services.AddSwaggerGen(options =>
        {
            options.EnableAnnotations(); // Para activar documentación en los controladores
            options.SwaggerDoc("v1", new() // TODO: Doucmentar controladores con anotations
            {
                Title = "Alquiler de Vehiculos API",
                Version = "v1",
                Description = "API para gestionar vehículos, usuarios y alquileres."
            });

            // Autenticación JWT
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Introduce tu token JWT."
            });

            // Aplicar seguridad a los endpoints
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

    }
}