
using Cassandra;
using APIAlquilerVehiculos.Configuration;
using Serilog;

public static class CassandraConnectionConfig
{
    public static IServiceCollection AddCassandraConnection(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        Log.Information("Configurando la conexión a Cassandra...");

        var cassandraConfig = configuration
            .GetSection("Cassandra")
            .Get<CassandraConfig>();

        if (cassandraConfig == null)
            throw new InvalidOperationException(
                "No se encontró la configuración de Cassandra.");

        if (string.IsNullOrWhiteSpace(cassandraConfig.ContactPoint))
            throw new InvalidOperationException(
                "El ContactPoint de Cassandra no está configurado.");

        if (string.IsNullOrWhiteSpace(cassandraConfig.Keyspace))
            throw new InvalidOperationException(
                "El Keyspace de Cassandra no está configurado.");

        ICluster cluster = Cluster.Builder()
            .AddContactPoint(cassandraConfig.ContactPoint)
            .WithPort(cassandraConfig.Port)
            .Build();

        try
        {
            Log.Information(
                "Conectando con Cassandra en {Host}:{Port}...",
                cassandraConfig.ContactPoint,
                cassandraConfig.Port);

            Cassandra.ISession session = cluster.Connect();

            session.Execute($@"
                CREATE KEYSPACE IF NOT EXISTS {cassandraConfig.Keyspace}
                WITH replication = {{
                    'class': 'SimpleStrategy',
                    'replication_factor': 1
                }}");

            session.ChangeKeyspace(cassandraConfig.Keyspace);

            services.AddSingleton<ICluster>(cluster);
            services.AddSingleton<Cassandra.ISession>(session);

            Log.Information(
                "Conexión a Cassandra configurada correctamente.");

            return services;
        }
        catch (Exception ex)
        {
            cluster.Dispose();
            Log.Error(ex, "Error al conectar con Cassandra.");
            throw;
        }
    }
}
