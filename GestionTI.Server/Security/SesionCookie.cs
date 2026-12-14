using System.Globalization;
using System.Security.Claims;
using GestionTI.Application.Security;
using GestionTI.Application.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace GestionTI.Server.Security;

/// <summary>
/// Sesión con cookie propia del sistema (cuentas de dbo.UsuariosSistema, sin Active Directory).
/// Cookie "__Host-GestionTI": HttpOnly, Secure, SameSite=Strict, cifrada por ASP.NET Data Protection.
/// En cada petición se revalida contra la base de datos: si la cuenta se desactiva o cambia la
/// contraseña (sello de seguridad), la sesión termina de inmediato.
/// </summary>
public static class SesionCookie
{
    public const string NombreCookie = "__Host-GestionTI";
    public const string ClaimId = "gti:id";
    public const string ClaimSello = "gti:sello";
    public const string ClaimDebeCambiar = "gti:debe_cambiar";
    public const string ClaimNombre = "gti:nombre";
    public static readonly TimeSpan Duracion = TimeSpan.FromHours(8);

    /// <summary>
    /// Arma la identidad. Si debe cambiar la contraseña NO recibe su rol: solo puede
    /// consultar su sesión, cambiar la contraseña y cerrar sesión.
    /// </summary>
    public static ClaimsPrincipal CrearPrincipal(SesionUsuario sesion)
    {
        ArgumentNullException.ThrowIfNull(sesion);
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, sesion.Usuario),
            new(ClaimId, sesion.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimSello, sesion.SelloSeguridad.ToString("N")),
            new(ClaimNombre, sesion.NombreCompleto),
        };

        if (sesion.DebeCambiarContrasena)
        {
            claims.Add(new Claim(ClaimDebeCambiar, "1"));
        }
        else if (AppRoles.All.Contains(sesion.Rol))
        {
            claims.Add(new Claim(ClaimTypes.Role, sesion.Rol));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role));
    }

    public static AuthenticationBuilder AddSesionCookie(this IServiceCollection services) =>
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = NombreCookie;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.Path = "/";
                options.Cookie.IsEssential = true;
                options.ExpireTimeSpan = Duracion;
                options.SlidingExpiration = true;

                // Es una API: responde 401/403 en lugar de redirigir a una página.
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = RevalidarAsync;
            });

    /// <summary>Cuenta desactivada, borrada o con otro sello → fuera. Rol o nombre cambiados → se actualizan.</summary>
    private static async Task RevalidarAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        if (!int.TryParse(principal?.FindFirstValue(ClaimId), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            await RechazarAsync(context);
            return;
        }

        var repositorio = context.HttpContext.RequestServices.GetRequiredService<ISeguridadRepository>();
        var sesion = await repositorio.ObtenerSesionAsync(id, context.HttpContext.RequestAborted);
        if (sesion is null || !sesion.Activo || sesion.SelloSeguridad.ToString("N") != principal!.FindFirstValue(ClaimSello))
        {
            await RechazarAsync(context);
            return;
        }

        var actualizado = CrearPrincipal(sesion);
        if (!MismosDatos(principal, actualizado))
        {
            context.ReplacePrincipal(actualizado);
            context.ShouldRenew = true;
        }
    }

    private static bool MismosDatos(ClaimsPrincipal a, ClaimsPrincipal b) =>
        a.Claims.Select(c => (c.Type, c.Value)).Order().SequenceEqual(b.Claims.Select(c => (c.Type, c.Value)).Order());

    private static async Task RechazarAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
