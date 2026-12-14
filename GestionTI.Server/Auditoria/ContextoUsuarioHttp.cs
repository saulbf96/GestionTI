using System.Diagnostics;
using GestionTI.Application.Auditoria;
using GestionTI.Application.Security;

namespace GestionTI.Server.Auditoria;

/// <summary>Quién hace la petición, a partir de la sesión de Windows y los encabezados.</summary>
public sealed class ContextoUsuarioHttp(IHttpContextAccessor accessor) : IContextoUsuario
{
    /// <summary>Encabezado que envía la app Android para identificarse (por defecto WEB).</summary>
    public const string CanalHeader = "X-GestionTI-Canal";

    public string? Usuario => Usuarios(accessor.HttpContext);

    public string? Roles => RolesDe(accessor.HttpContext);

    public string? Ip => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string Canal => CanalDe(accessor.HttpContext);

    public string? TraceId => TraceIdDe(accessor.HttpContext);

    internal static string? Usuarios(HttpContext? context) =>
        context is null ? null : context.User.Identity?.IsAuthenticated == true ? context.User.Identity.Name : "ANONIMO";

    internal static string? RolesDe(HttpContext? context)
    {
        if (context is null)
        {
            return null;
        }

        var roles = AppRoles.All.Where(context.User.IsInRole).ToList();
        return roles.Count == 0 ? null : string.Join(',', roles);
    }

    internal static string CanalDe(HttpContext? context) =>
        context is null ? "SISTEMA"
        : string.Equals(context.Request.Headers[CanalHeader], "APP", StringComparison.OrdinalIgnoreCase) ? "APP"
        : "WEB";

    /// <summary>El mismo traceId que ve el usuario en los mensajes de error (ProblemDetails).</summary>
    internal static string? TraceIdDe(HttpContext? context) =>
        context is null ? null : Activity.Current?.Id ?? context.TraceIdentifier;
}
