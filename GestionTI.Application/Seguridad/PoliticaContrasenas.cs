namespace GestionTI.Application.Seguridad;

/// <summary>
/// Reglas para una contraseña nueva (OWASP ASVS / NIST 800-63B): longitud mínima de 12,
/// letras y números, que no contenga el usuario y que sea distinta de la actual.
/// </summary>
public static class PoliticaContrasenas
{
    public const int LongitudMinima = 12;
    public const int LongitudMaxima = 128;

    /// <summary>Mensajes de error (vacío = cumple).</summary>
    public static IReadOnlyList<string> Validar(string usuario, string? nueva, string? actual)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        var errores = new List<string>();
        if (string.IsNullOrEmpty(nueva))
        {
            errores.Add("Captura la nueva contraseña.");
            return errores;
        }

        if (nueva.Length < LongitudMinima)
        {
            errores.Add($"Debe tener al menos {LongitudMinima} caracteres.");
        }

        if (nueva.Length > LongitudMaxima)
        {
            errores.Add($"Debe tener como máximo {LongitudMaxima} caracteres.");
        }

        if (!nueva.Any(char.IsLetter) || !nueva.Any(char.IsDigit))
        {
            errores.Add("Debe combinar letras y números.");
        }

        if (usuario.Length > 0 && nueva.Contains(usuario, StringComparison.OrdinalIgnoreCase))
        {
            errores.Add("No debe contener tu usuario.");
        }

        if (actual is not null && string.Equals(nueva, actual, StringComparison.Ordinal))
        {
            errores.Add("Debe ser distinta de la contraseña actual.");
        }

        return errores;
    }
}
