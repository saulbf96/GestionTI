namespace GestionTI.Application.Seguridad;

/// <summary>Datos para validar un inicio de sesión (incluye el hash; nunca sale de la API).</summary>
public sealed record CredencialUsuario(
    int Id, string Usuario, string NombreCompleto, string Rol, string HashContrasena,
    bool DebeCambiarContrasena, DateTime? BloqueadoHasta, bool Activo, Guid SelloSeguridad)
{
    public SesionUsuario ToSesion() => new(Id, Usuario, NombreCompleto, Rol, DebeCambiarContrasena, Activo, SelloSeguridad);
}

/// <summary>Datos vigentes de la cuenta (sin hash) para armar y revalidar la sesión.</summary>
/// <param name="SelloSeguridad">Cambia al cambiar la contraseña: invalida las demás sesiones.</param>
public sealed record SesionUsuario(
    int Id, string Usuario, string NombreCompleto, string Rol, bool DebeCambiarContrasena, bool Activo, Guid SelloSeguridad);

/// <summary>Resultado de comparar una contraseña con su hash.</summary>
public enum ResultadoVerificacion
{
    Incorrecta,
    Correcta,

    /// <summary>Correcta, pero el hash usa parámetros viejos: conviene recalcularlo.</summary>
    CorrectaRecalcular,
}

/// <summary>Resultado de un intento de inicio de sesión.</summary>
public sealed record ResultadoInicioSesion(bool Exito, SesionUsuario? Sesion)
{
    public static ResultadoInicioSesion Fallido { get; } = new(false, null);
}
