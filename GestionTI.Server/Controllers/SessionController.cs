using System.Security.Claims;
using GestionTI.Application.Security;
using GestionTI.Server.Contracts;
using GestionTI.Server.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionTI.Server.Controllers;

/// <summary>
/// Datos de la sesión actual. Angular lo usa para mostrar el nombre y ocultar
/// menús y botones según el rol (la seguridad real se valida en cada endpoint).
/// Solo exige sesión iniciada: también responde si la contraseña debe cambiarse.
/// </summary>
[ApiController]
[Route("api/session")]
[Authorize]
public sealed class SessionController : ControllerBase
{
    [HttpGet]
    public ActionResult<SessionResponse> Get() => Crear(User);

    internal static SessionResponse Crear(ClaimsPrincipal user) =>
        new(
            user.Identity?.Name ?? string.Empty,
            user.FindFirstValue(SesionCookie.ClaimNombre) ?? user.Identity?.Name ?? string.Empty,
            AppRoles.All.Where(user.IsInRole).ToList(),
            user.HasClaim(SesionCookie.ClaimDebeCambiar, "1"));
}
