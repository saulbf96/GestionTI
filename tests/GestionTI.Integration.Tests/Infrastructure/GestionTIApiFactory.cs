using GestionTI.Application.Auditoria;
using GestionTI.Application.Catalogos;
using GestionTI.Application.Colaboradores;
using GestionTI.Server.Security;
using GestionTI.Application.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>
/// Levanta la API en memoria con autenticación simulada y grupos de AD de prueba.
/// Por defecto los catálogos son falsos (en memoria); <see cref="BaseDatosApiFactory"/>
/// usa la base de datos real.
/// </summary>
public class GestionTIApiFactory : WebApplicationFactory<Program>
{
    public const string AdminGroup = @"TEST\GG_GestionTI_Admin";
    public const string TechnicianGroup = @"TEST\GG_GestionTI_Tecnico";
    public const string ReadOnlyGroup = @"TEST\GG_GestionTI_Consulta";

    public RecordingAccessDeniedLog AccessDeniedLog { get; } = new();

    public FakeCatalogoRepository Catalogos { get; } = new();

    public FakeColaboradorRepository Colaboradores { get; } = new();

    /// <summary>Peticiones auditadas (en ambos modos, para poder verificarlas sin leer la tabla).</summary>
    public RecordingAuditoriaRepository Auditoria { get; } = new();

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
            ["Security:Groups:Admin:0"] = AdminGroup,
            ["Security:Groups:Technician:0"] = TechnicianGroup,
            ["Security:Groups:ReadOnly:0"] = ReadOnlyGroup,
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
            services.AddSingleton<IAuthenticationSchemeProvider, TestAuthenticationSchemeProvider>();

            services.AddSingleton<IAccessDeniedLog>(AccessDeniedLog);

            if (ConnectionString is null)
            {
                services.AddSingleton<ICatalogoRepository>(Catalogos);
                services.AddSingleton<IColaboradorRepository>(Colaboradores);
                services.AddSingleton<IAuditoriaRepository>(Auditoria);
            }
        });
    }
}
