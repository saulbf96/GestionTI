using System.Net;
using System.Net.Http.Json;
using GestionTI.Application.Security;
using GestionTI.Application.Seguridad;
using GestionTI.Integration.Tests.Infrastructure;
using GestionTI.Server.Contracts;
using GestionTI.Server.Controllers;
using GestionTI.Server.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTI.Integration.Tests.Seguridad;

/// <summary>Inicio de sesión con cuentas propias del sistema (cookie, bloqueo, mensajes genéricos).</summary>
public sealed class AuthApiTests(GestionTIApiFactory factory) : IClassFixture<GestionTIApiFactory>
{
    private const string Contrasena = "Correcta2026Segura";
    private static readonly Uri Login = new("/api/auth/login", UriKind.Relative);
    private static readonly Uri Cambiar = new("/api/auth/cambiar-contrasena", UriKind.Relative);
    private static int _siguienteId = 100;

    private IHasherContrasenas Hasher => factory.Services.GetRequiredService<IHasherContrasenas>();

    private string NuevaCuenta(string usuario, bool debeCambiar = false, bool activo = true, string rol = AppRoles.Technician)
    {
        factory.Seguridad.Agregar(new CredencialUsuario(
            Interlocked.Increment(ref _siguienteId), usuario, $"Nombre de {usuario}", rol, Hasher.Calcular(Contrasena),
            debeCambiar, null, activo, Guid.NewGuid()));
        return usuario;
    }

    private HttpClient Anonimo()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(CsrfHeaderMiddleware.Header, "1");
        return client;
    }

    [Fact]
    public async Task Login_Correcto_RegresaSesionYCookieSegura()
    {
        var usuario = NuevaCuenta("login.ok");

        var response = await Anonimo().PostAsJsonAsync(Login, new { usuario = "  LOGIN.OK ", contrasena = Contrasena });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sesion = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(sesion);
        Assert.Equal(usuario, sesion.UserName);
        Assert.Equal("Nombre de login.ok", sesion.NombreCompleto);
        Assert.Equal([AppRoles.Technician], sesion.Roles);
        Assert.False(sesion.DebeCambiarContrasena);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(SesionCookie.NombreCookie + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains((usuario, true), factory.Seguridad.Accesos);

        // La auditoría queda con el usuario que entró.
        var registro = await factory.Auditoria.EsperarAsync(r => r.Ruta == "/api/auth/login" && r.Usuario == usuario);
        Assert.Equal(200, registro.CodigoHttp);
    }

    [Fact]
    public async Task Login_ContrasenaIncorrecta_Responde401ConMensajeGenerico()
    {
        var usuario = NuevaCuenta("login.mal");

        var response = await Anonimo().PostAsJsonAsync(Login, new { usuario, contrasena = "Otra2026Contrasena" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(AuthController.MensajeFallo, problema?.Detail);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Contains((usuario, false), factory.Seguridad.Accesos);
    }

    [Theory]
    [InlineData("no.existe")]
    [InlineData("login.inactivo")]
    public async Task Login_CuentaInexistenteOInactiva_MismoMensajeQueContrasenaIncorrecta(string usuario)
    {
        NuevaCuenta("login.inactivo", activo: false);

        var response = await Anonimo().PostAsJsonAsync(Login, new { usuario, contrasena = Contrasena });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(AuthController.MensajeFallo, problema?.Detail);
    }

    [Fact]
    public async Task Login_CincoFallos_BloqueaLaCuentaAunConLaContrasenaCorrecta()
    {
        var usuario = NuevaCuenta("login.bloqueo");
        var client = Anonimo();
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync(Login, new { usuario, contrasena = "Mala2026Contrasena" });
        }

        var response = await client.PostAsJsonAsync(Login, new { usuario, contrasena = Contrasena });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotNull(factory.Seguridad.Cuenta(usuario)?.BloqueadoHasta);
    }

    [Fact]
    public async Task Login_SinEncabezadoCsrf_Responde403()
    {
        var usuario = NuevaCuenta("login.csrf");

        var response = await factory.CreateClient().PostAsJsonAsync(Login, new { usuario, contrasena = Contrasena });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Login_DebeCambiarContrasena_EntraSinRoles()
    {
        NuevaCuenta("login.temporal", debeCambiar: true, rol: AppRoles.Admin);

        var response = await Anonimo().PostAsJsonAsync(Login, new { usuario = "login.temporal", contrasena = Contrasena });

        var sesion = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(sesion);
        Assert.True(sesion.DebeCambiarContrasena);
        Assert.Empty(sesion.Roles);
    }

    [Fact]
    public async Task Login_SinDatos_Responde400PorCampo()
    {
        var response = await Anonimo().PostAsJsonAsync(Login, new { usuario = "", contrasena = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("usuario", problema!.Errors.Keys);
        Assert.Contains("contrasena", problema.Errors.Keys);
    }

    [Fact]
    public async Task CambiarContrasena_NoCumpleReglas_Responde400PorCampo()
    {
        var usuario = NuevaCuenta("cambio.reglas", debeCambiar: true);
        var client = factory.CreateClientConCsrf(usuario);

        var response = await client.PostAsJsonAsync(Cambiar, new
        {
            contrasenaActual = "NoEsLaActual1",
            nuevaContrasena = "cambio.reglas1",
            confirmacion = "cambio.reglas1",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("contrasenaActual", problema!.Errors.Keys);
        Assert.Contains("No debe contener tu usuario.", problema.Errors["nuevaContrasena"]);
    }

    [Fact]
    public async Task CambiarContrasena_Correcta_QuitaLaObligacionYEntregaElRol()
    {
        var usuario = NuevaCuenta("cambio.ok", debeCambiar: true);
        var client = factory.CreateClientConCsrf(usuario);

        var response = await client.PostAsJsonAsync(Cambiar, new
        {
            contrasenaActual = Contrasena,
            nuevaContrasena = "NuevaClave2027Larga",
            confirmacion = "NuevaClave2027Larga",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sesion = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(sesion!.DebeCambiarContrasena);
        Assert.Equal([AppRoles.Technician], sesion.Roles);
        Assert.Equal(ResultadoVerificacion.Correcta, Hasher.Verificar(factory.Seguridad.Cuenta(usuario)!.HashContrasena, "NuevaClave2027Larga"));
    }

    [Fact]
    public async Task CambiarContrasena_SinSesion_Responde401()
    {
        var response = await Anonimo().PostAsJsonAsync(Cambiar, new { contrasenaActual = "a", nuevaContrasena = "b", confirmacion = "b" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
