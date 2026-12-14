using System.Security.Claims;
using GestionTI.Application.Seguridad;
using GestionTI.Server.Auditoria;
using GestionTI.Server.Contracts;
using GestionTI.Server.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GestionTI.Server.Controllers;

/// <summary>
/// Inicio y cierre de sesión con cuentas propias del sistema. Todas las peticiones quedan
/// en la auditoría (PETICION) con el usuario que se intentó usar.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(ServicioAutenticacion autenticacion) : ControllerBase
{
    /// <summary>Mismo mensaje para usuario inexistente, inactivo, bloqueado o contraseña incorrecta.</summary>
    public const string MensajeFallo =
        "Usuario o contraseña incorrectos. Después de 5 intentos fallidos la cuenta se bloquea 15 minutos.";

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(LimiteInicioSesion.Politica)]
    public async Task<ActionResult<SessionResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var usuario = ServicioAutenticacion.Normalizar(request.Usuario);
        MensajeAuditoria.Establecer(HttpContext, $"Inicio de sesión: {Recortar(usuario, 50)}");

        var resultado = await autenticacion.IniciarSesionAsync(usuario, request.Contrasena, cancellationToken);
        if (!resultado.Exito)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No se pudo iniciar sesión", detail: MensajeFallo);
        }

        var principal = SesionCookie.CrearPrincipal(resultado.Sesion!);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        // Para que la auditoría de esta petición quede con el usuario que entró.
        HttpContext.User = principal;
        return SessionController.Crear(principal);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>Disponible aunque deba cambiar la contraseña (solo exige sesión iniciada).</summary>
    [HttpPost("cambiar-contrasena")]
    [Authorize]
    public async Task<ActionResult<SessionResponse>> CambiarContrasena(
        CambiarContrasenaRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sesion = await autenticacion.CambiarContrasenaAsync(
            User.Identity!.Name!, request.ContrasenaActual, request.NuevaContrasena, request.Confirmacion, cancellationToken);

        // Nuevo sello: esta sesión sigue; las demás quedan cerradas.
        var principal = SesionCookie.CrearPrincipal(sesion);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        HttpContext.User = principal;
        return SessionController.Crear(principal);
    }

    private static string Recortar(string valor, int max) => valor.Length <= max ? valor : valor[..max];
}
