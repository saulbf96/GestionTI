using GestionTI.Application.Auditoria;
using GestionTI.Application.Catalogos;
using GestionTI.Application.Colaboradores;
using GestionTI.Server.Security;
using GestionTI.Application.Security;
using GestionTI.Application.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>
/// Levanta la API en memoria con autenticación simulada (usuario y rol por encabezados).
/// Por defecto los catálogos son falsos (en memoria); <see cref="BaseDatosApiFactory"/>
/// usa la base de datos real.
/// </summary>
public class GestionTIApiFactory : WebApplicationFactory<Program>
{
    // El rol viaja tal cual en el encabezado de prueba (ya no hay grupos de AD).
    public const string AdminGroup = AppRoles.Admin;
    public const string TechnicianGroup = AppRoles.Technician;
    public const string ReadOnlyGroup = AppRoles.ReadOnly;

    public RecordingAccessDeniedLog AccessDeniedLog { get; } = new();

    public FakeCatalogoRepository Catalogos { get; } = new();

    public FakeColaboradorRepository Colaboradores { get; } = new();

    /// <summary>Peticiones auditadas (en ambos modos, para poder verificarlas sin leer la tabla).</summary>
    public RecordingAuditoriaRepository Auditoria { get; } = new();

    /// <summary>Cuentas del sistema en memoria (inicio de sesión).</summary>
    public FakeSeguridadRepository Seguridad { get; } = new();

    /// <summary>Cadena de conexión real; null = usar repositorios falsos.</summary>
    protected virtual string? ConnectionString => null;

    public HttpClient CreateClientAs(string user, params string[] groups)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, user);
        if (groups.Length > 0)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.GroupsHeader, string.Join(',', groups));
        }

        return client;
    }

    /// <summary>Cliente como el de Angular: además de la sesión, manda el encabezado anti-CSRF.</summary>
    public HttpClient CreateClientConCsrf(string user, params string[] groups)
    {
        var client = CreateClientAs(user, groups);
        client.DefaultRequestHeaders.Add(CsrfHeaderMiddleware.Header, "1");
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seguridad:IntentosLoginPorMinuto"] = "1000",
            ["ConnectionStrings:GestionTI"] = ConnectionString,
        }));

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
                {
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            services.AddSingleton<IAccessDeniedLog>(AccessDeniedLog);

            if (ConnectionString is null)
            {
                services.AddSingleton<ICatalogoRepository>(Catalogos);
                services.AddSingleton<IColaboradorRepository>(Colaboradores);
                services.AddSingleton<IAuditoriaRepository>(Auditoria);
                services.AddSingleton<ISeguridadRepository>(Seguridad);
            }
        });
    }
}
