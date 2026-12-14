namespace GestionTI.Application.Seguridad;

/// <summary>Cuentas del sistema por el único SP del módulo (dbo.usp_Seguridad).</summary>
public interface ISeguridadRepository
{
    /// <summary>null si la cuenta no existe.</summary>
    Task<CredencialUsuario?> ObtenerCredencialAsync(string usuario, CancellationToken cancellationToken);

    /// <summary>Registra el intento. En fallo suma un intento (al 5.º bloquea 15 min).</summary>
    Task RegistrarAccesoAsync(int id, string usuario, bool exito, string? nuevoHash, CancellationToken cancellationToken);

    /// <summary>null si la cuenta ya no existe.</summary>
    Task<SesionUsuario?> ObtenerSesionAsync(int id, CancellationToken cancellationToken);

    /// <summary>Guarda el nuevo hash y genera un nuevo sello de seguridad.</summary>
    Task<SesionUsuario> CambiarContrasenaAsync(int id, string usuario, string nuevoHash, CancellationToken cancellationToken);
}

/// <summary>Hash de contraseñas (PBKDF2-SHA512). La implementación vive en Infrastructure.</summary>
public interface IHasherContrasenas
{
    string Calcular(string contrasena);

    /// <summary>Compara en tiempo constante.</summary>
    ResultadoVerificacion Verificar(string hash, string contrasena);
}
