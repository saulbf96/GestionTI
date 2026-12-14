using GestionTI.Application.Exceptions;

namespace GestionTI.Application.Seguridad;

/// <summary>
/// Inicio de sesión y cambio de contraseña con cuentas propias del sistema.
/// La respuesta de error es la misma si el usuario no existe, está inactivo, bloqueado o la
/// contraseña es incorrecta (no revela qué cuentas existen), y siempre se calcula un hash
/// para que el tiempo de respuesta tampoco lo revele.
/// </summary>
public sealed class ServicioAutenticacion(ISeguridadRepository repositorio, IHasherContrasenas hasher, TimeProvider reloj)
{
    /// <summary>Usuario normalizado (minúsculas, sin espacios). Máx. 50 como en la tabla.</summary>
    public static string Normalizar(string? usuario) => (usuario ?? string.Empty).Trim().ToLowerInvariant();

    public async Task<ResultadoInicioSesion> IniciarSesionAsync(string? usuario, string? contrasena, CancellationToken cancellationToken)
    {
        var login = Normalizar(usuario);
        contrasena ??= string.Empty;

        var credencial = login.Length is > 0 and <= 50 && contrasena.Length <= PoliticaContrasenas.LongitudMaxima
            ? await repositorio.ObtenerCredencialAsync(login, cancellationToken)
            : null;

        if (credencial is null || !credencial.Activo || EstaBloqueada(credencial))
        {
            // Mismo costo que una verificación real.
            hasher.Verificar(HashSenuelo.Valor, contrasena);
            return ResultadoInicioSesion.Fallido;
        }

        var resultado = hasher.Verificar(credencial.HashContrasena, contrasena);
        if (resultado == ResultadoVerificacion.Incorrecta)
        {
            await repositorio.RegistrarAccesoAsync(credencial.Id, credencial.Usuario, exito: false, nuevoHash: null, cancellationToken);
            return ResultadoInicioSesion.Fallido;
        }

        var nuevoHash = resultado == ResultadoVerificacion.CorrectaRecalcular ? hasher.Calcular(contrasena) : null;
        await repositorio.RegistrarAccesoAsync(credencial.Id, credencial.Usuario, exito: true, nuevoHash, cancellationToken);
        return new ResultadoInicioSesion(true, credencial.ToSesion());
    }

    /// <summary>Cambia la contraseña del usuario de la sesión. Errores por campo (400).</summary>
    public async Task<SesionUsuario> CambiarContrasenaAsync(
        string usuario, string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken)
    {
        var errores = new Dictionary<string, string[]>();

        var credencial = await repositorio.ObtenerCredencialAsync(Normalizar(usuario), cancellationToken)
            ?? throw new NotFoundException("La cuenta no existe.");

        if (string.IsNullOrEmpty(actual) || hasher.Verificar(credencial.HashContrasena, actual) == ResultadoVerificacion.Incorrecta)
        {
            errores["contrasenaActual"] = ["La contraseña actual no es correcta."];
        }

        var reglas = PoliticaContrasenas.Validar(credencial.Usuario, nueva, actual);
        if (reglas.Count > 0)
        {
            errores["nuevaContrasena"] = [.. reglas];
        }
        else if (!string.Equals(nueva, confirmacion, StringComparison.Ordinal))
        {
            errores["confirmacion"] = ["La confirmación no coincide con la nueva contraseña."];
        }

        if (errores.Count > 0)
        {
            throw new DataValidationException("Revisa los datos capturados.", errores, isConflict: false);
        }

        return await repositorio.CambiarContrasenaAsync(credencial.Id, credencial.Usuario, hasher.Calcular(nueva!), cancellationToken);
    }

    private bool EstaBloqueada(CredencialUsuario credencial) =>
        credencial.BloqueadoHasta is { } hasta && DateTime.SpecifyKind(hasta, DateTimeKind.Utc) > reloj.GetUtcNow().UtcDateTime;

    /// <summary>Hash válido de una contraseña aleatoria, solo para igualar tiempos.</summary>
    private static class HashSenuelo
    {
        public const string Valor =
            "PBKDF2-SHA512$210000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";
    }
}
