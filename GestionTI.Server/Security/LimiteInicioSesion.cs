using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace GestionTI.Server.Security;

/// <summary>
/// Límite de intentos de inicio de sesión por IP (contra fuerza bruta y relleno de credenciales).
/// Se suma al bloqueo por cuenta (5 fallos = 15 min) que aplica la base de datos.
/// Configurable en "Seguridad:IntentosLoginPorMinuto" (por omisión 10).
/// </summary>
public static class LimiteInicioSesion
{
    public const string Politica = "login";

    public static IServiceCollection AddLimiteInicioSesion(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await Results.Problem(
                        statusCode: StatusCodes.Status429TooManyRequests,
                        title: "Demasiados intentos",
                        detail: "Demasiados intentos de inicio de sesión desde este equipo. Espera un minuto.")
                    .ExecuteAsync(context.HttpContext);
            };
            options.AddPolicy(Politica, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
                _ => new FixedWindowRateLimiterOptions
                {
                    // Se lee al crear el límite de cada IP (así respeta la configuración vigente).
                    PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                        .GetValue("Seguridad:IntentosLoginPorMinuto", 10),
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });
}
