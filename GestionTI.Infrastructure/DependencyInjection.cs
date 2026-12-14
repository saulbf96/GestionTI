using GestionTI.Application.Auditoria;
using GestionTI.Application.Catalogos;
using GestionTI.Application.Colaboradores;
using GestionTI.Application.Security;
using GestionTI.Application.Seguridad;
using GestionTI.Infrastructure.Auditoria;
using GestionTI.Infrastructure.Catalogos;
using GestionTI.Infrastructure.Colaboradores;
using GestionTI.Infrastructure.Persistence;
using GestionTI.Infrastructure.Security;
using GestionTI.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTI.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "GestionTI";

    /// <summary>
    /// Registra base de datos, Active Directory y demás servicios externos.
    /// Requiere que la capa web registre <see cref="IContextoUsuario"/> (quién hace la petición).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // La cadena de conexión se lee hasta que se usa la base de datos,
        // así la API puede arrancar aunque todavía no esté configurada.
        services.AddDbContext<GestionTIDbContext>((serviceProvider, options) =>
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Falta la cadena de conexión 'ConnectionStrings:{ConnectionStringName}'. " +
                    "En desarrollo configúrala con user-secrets; en servidores, con variables de entorno.");
            }

            options.UseSqlServer(connectionString);

            // Usuario, roles, IP, canal y TraceId viajan a SQL Server para la auditoría de los SPs.
            options.AddInterceptors(new ContextoSesionInterceptor(serviceProvider.GetRequiredService<IContextoUsuario>()));
        });

        services.AddScoped<IAccessDeniedLog, LoggingAccessDeniedLog>();
        services.AddScoped<ICatalogoRepository, CatalogoRepository>();
        services.AddScoped<IColaboradorRepository, ColaboradorRepository>();
        services.AddScoped<IAuditoriaRepository, AuditoriaRepository>();
        services.AddScoped<ISeguridadRepository, SeguridadRepository>();
        services.AddSingleton<IHasherContrasenas, HasherPbkdf2>();

        return services;
    }
}
