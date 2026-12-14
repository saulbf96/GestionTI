namespace GestionTI.Application.Auditoria;

/// <summary>Una llamada a la API, tal como se guarda en dbo.Auditoria (Tipo PETICION).</summary>
public sealed record RegistroPeticion(
    string Usuario,
    string? Roles,
    string Modulo,
    string Metodo,
    string? IdRegistro,
    string Ruta,
    int CodigoHttp,
    ResultadoAuditoria Resultado,
    string? Mensaje,
    long DuracionMs,
    string? Ip,
    string Canal,
    string? TraceId);

/// <summary>Resultado de una operación auditada.</summary>
public enum ResultadoAuditoria
{
    /// <summary>2xx y 3xx.</summary>
    Exito,

    /// <summary>400, 404, 409...: el sistema rechazó la operación por una regla o un dato.</summary>
    Rechazado,

    /// <summary>401 y 403.</summary>
    Denegado,

    /// <summary>5xx.</summary>
    Error,
}
