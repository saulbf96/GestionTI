using GestionTI.Server.Auditoria;
using Microsoft.AspNetCore.Mvc;

namespace GestionTI.Server.Security;

/// <summary>
/// Protección CSRF (OWASP): toda petición a /api que modifica datos (POST, PUT, PATCH,
/// DELETE) debe traer el encabezado <see cref="Header"/>. Un sitio externo no puede
/// agregarlo sin permiso de CORS (que no se da), así que no puede aprovechar la sesión
/// de Windows del usuario. Angular lo agrega con un interceptor; la app Android también.
/// </summary>
public sealed class CsrfHeaderMiddleware(RequestDelegate next)
{
    public const string Header = "X-GestionTI-Csrf";

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetails)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(problemDetails);

        var modifica = !(HttpMethods.IsGet(context.Request.Method)
                         || HttpMethods.IsHead(context.Request.Method)
                         || HttpMethods.IsOptions(context.Request.Method));

        if (modifica
            && context.Request.Path.StartsWithSegments("/api")
            && !string.Equals(context.Request.Headers[Header], "1", StringComparison.Ordinal))
        {
            const string detalle = "La solicitud no trae el encabezado de seguridad. Recarga la página e inténtalo de nuevo.";
            MensajeAuditoria.Establecer(context, "Rechazada por protección CSRF");
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await problemDetails.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Solicitud no permitida",
                    Detail = detalle,
                },
            });
            return;
        }

        await next(context);
    }
}
