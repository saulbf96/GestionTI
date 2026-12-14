namespace GestionTI.Server.Contracts;

/// <param name="UserName">Usuario del sistema (p. ej. "admin").</param>
/// <param name="NombreCompleto">Nombre para mostrar.</param>
/// <param name="Roles">Roles de la aplicación (vacío mientras deba cambiar la contraseña).</param>
/// <param name="DebeCambiarContrasena">true = Angular manda a la pantalla de cambio de contraseña.</param>
public sealed record SessionResponse(string UserName, string NombreCompleto, IReadOnlyList<string> Roles, bool DebeCambiarContrasena);
