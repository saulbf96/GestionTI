using System.Diagnostics;
using GestionTI.Application.Auditoria;

namespace GestionTI.Server.Auditoria;

/// <summary>
/// Registra en dbo.Auditoria TODAS las llamadas a /api: consultas, cambios, accesos
/// denegados y errores (ISO 27001 A.8.15, PCI DSS 10). Va al inicio del pipeline para
/// conocer el código final de la respuesta, y escribe DESPUÉS de enviarla para no
/// hacer esperar al usuario. Si la escritura falla, queda en el log del servidor.
/// </summary>
public sealed partial class AuditoriaPeticionesMiddleware(
    RequestDelegate next, IServiceScopeFactory scopeFactory, ILogger<AuditoriaPeticionesMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.Request.Path.StartsWithSegments("/api", out var resto))
        {
            await next(context);
            return;
        }

        var reloj = Stopwatch.StartNew();
        var traceId = ContextoUsuarioHttp.TraceIdDe(context);
        try
        {
            await next(context);
        }
        finally
        {
            reloj.Stop();
            var registro = Crear(context, resto.Value ?? string.Empty, reloj.ElapsedMilliseconds, traceId);
            context.Response.OnCompleted(() => GuardarAsync(registro));
        }
    }

    private static RegistroPeticion Crear(HttpContext context, string resto, long duracionMs, string? traceId)
    {
        // /api/colaboradores/15 → módulo COLABORADORES, registro "15".
        var partes = resto.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var modulo = partes.Length > 0 ? partes[0].ToUpperInvariant() : "API";
        var idRegistro = partes.Length > 1 ? partes[1] : null;
        var codigo = context.Response.StatusCode;
        var resultado = codigo switch
        {
            StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden => ResultadoAuditoria.Denegado,
            >= 500 => ResultadoAuditoria.Error,
            >= 400 => ResultadoAuditoria.Rechazado,
            _ => ResultadoAuditoria.Exito,
        };

        return new RegistroPeticion(
            ContextoUsuarioHttp.Usuarios(context) ?? "ANONIMO",
            ContextoUsuarioHttp.RolesDe(context),
            modulo,
            context.Request.Method,
            idRegistro,
            context.Request.Path + context.Request.QueryString,
            codigo,
            resultado,
            context.Items.TryGetValue(MensajeAuditoria.Llave, out var mensaje) ? mensaje as string : null,
            duracionMs,
            context.Connection.RemoteIpAddress?.ToString(),
            ContextoUsuarioHttp.CanalDe(context),
            traceId);
    }

    private async Task GuardarAsync(RegistroPeticion registro)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var auditoria = scope.ServiceProvider.GetRequiredService<IAuditoriaRepository>();
            await auditoria.RegistrarPeticionAsync(registro, CancellationToken.None);
        }
#pragma warning disable CA1031 // La auditoría nunca debe tumbar la aplicación; el fallo queda en el log.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogFalloAuditoria(logger, ex, registro.Usuario, registro.Metodo, registro.Ruta, registro.TraceId);
        }
    }

    [LoggerMessage(EventId = 5100, Level = LogLevel.Critical,
        Message = "No se pudo guardar la auditoría de {Usuario} {Metodo} {Ruta} (traceId {TraceId})")]
    private static partial void LogFalloAuditoria(
        ILogger logger, Exception exception, string usuario, string metodo, string ruta, string? traceId);
}

/// <summary>Permite que otras partes (p. ej. el manejador de errores) agreguen un mensaje a la auditoría.</summary>
public static class MensajeAuditoria
{
    public const string Llave = "GestionTI.Auditoria.Mensaje";

    public static void Establecer(HttpContext context, string? mensaje)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Items[Llave] = mensaje;
    }
}
