namespace GestionTI.Application.Auditoria;

/// <summary>
/// Quién está haciendo la petición. Se envía a SQL Server (SESSION_CONTEXT) en cada
/// comando para que los SPs registren en la auditoría al usuario real.
/// </summary>
public interface IContextoUsuario
{
    /// <summary>Cuenta de red (DOMINIO\usuario); null fuera de una petición web.</summary>
    string? Usuario { get; }

    /// <summary>Roles de la aplicación separados por coma.</summary>
    string? Roles { get; }

    string? Ip { get; }

    /// <summary>WEB, APP (Android) o SISTEMA.</summary>
    string Canal { get; }

    /// <summary>Identificador de la petición; liga la auditoría de la petición con la de los datos.</summary>
    string? TraceId { get; }
}
