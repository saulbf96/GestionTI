using GestionTI.Application.Exceptions;
using GestionTI.Domain.Exceptions;
using GestionTI.Server.Auditoria;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GestionTI.Server.Errors;

/// <summary>
/// Convierte las excepciones en respuestas ProblemDetails.
/// Nunca expone detalles internos: los errores inesperados se registran en el log
/// y el usuario solo recibe un mensaje genérico con el traceId.
/// </summary>
public sealed partial class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is DataValidationException validacion)
        {
            return await EscribirValidacionAsync(httpContext, validacion);
        }

        var (status, title, detail) = exception switch
        {
            NotFoundException e => (StatusCodes.Status404NotFound, "No encontrado", e.Message),
            BusinessRuleException e => (StatusCodes.Status409Conflict, "No se puede completar la operación", e.Message),
            _ => (StatusCodes.Status500InternalServerError, "Error interno",
                "Ocurrió un error inesperado. Si continúa, comunícate con el área de TI y comparte el traceId."),
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnhandledException(logger, exception, httpContext.TraceIdentifier);
        }

        MensajeAuditoria.Establecer(httpContext, status == StatusCodes.Status500InternalServerError ? exception.GetType().Name : detail);
        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = detail },
        });
    }

    /// <summary>
    /// Datos inválidos (400) o en conflicto con otro registro (409), con el error por campo
    /// en "errors" (mismo formato que las validaciones automáticas de ASP.NET).
    /// </summary>
    private async ValueTask<bool> EscribirValidacionAsync(HttpContext httpContext, DataValidationException exception)
    {
        var status = exception.IsConflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        MensajeAuditoria.Establecer(httpContext, exception.Message);
        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ValidationProblemDetails(exception.Errors.ToDictionary(e => e.Key, e => e.Value))
            {
                Status = status,
                Title = exception.IsConflict ? "Ya existe un registro con esos datos" : "Revisa los datos capturados",
                Detail = exception.Message,
            },
        });
    }

    [LoggerMessage(EventId = 5000, Level = LogLevel.Error, Message = "Error no controlado (traceId {TraceId})")]
    private static partial void LogUnhandledException(ILogger logger, Exception exception, string traceId);
}
