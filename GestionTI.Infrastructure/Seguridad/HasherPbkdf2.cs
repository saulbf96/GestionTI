using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using GestionTI.Application.Seguridad;

namespace GestionTI.Infrastructure.Seguridad;

/// <summary>
/// PBKDF2-HMAC-SHA512 con 210,000 iteraciones (OWASP Password Storage Cheat Sheet),
/// sal aleatoria de 16 bytes y clave de 32 bytes.
/// Formato: "PBKDF2-SHA512$iteraciones$sal$hash" (sal y hash en Base64).
/// </summary>
internal sealed class HasherPbkdf2 : IHasherContrasenas
{
    public const string Prefijo = "PBKDF2-SHA512";
    public const int Iteraciones = 210_000;
    private const int BytesSal = 16;
    private const int BytesHash = 32;

    public string Calcular(string contrasena)
    {
        ArgumentNullException.ThrowIfNull(contrasena);
        var sal = RandomNumberGenerator.GetBytes(BytesSal);
        var hash = Derivar(contrasena, sal, Iteraciones, BytesHash);
        return string.Join('$', Prefijo, Iteraciones.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(sal), Convert.ToBase64String(hash));
    }

    public ResultadoVerificacion Verificar(string hash, string contrasena)
    {
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(contrasena);

        var partes = hash.Split('$');
        if (partes.Length != 4 || partes[0] != Prefijo ||
            !int.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iteraciones) ||
            iteraciones is < 10_000 or > 10_000_000)
        {
            return ResultadoVerificacion.Incorrecta;
        }

        byte[] sal, esperado;
        try
        {
            sal = Convert.FromBase64String(partes[2]);
            esperado = Convert.FromBase64String(partes[3]);
        }
        catch (FormatException)
        {
            return ResultadoVerificacion.Incorrecta;
        }

        if (esperado.Length == 0)
        {
            return ResultadoVerificacion.Incorrecta;
        }

        var calculado = Derivar(contrasena, sal, iteraciones, esperado.Length);
        if (!CryptographicOperations.FixedTimeEquals(calculado, esperado))
        {
            return ResultadoVerificacion.Incorrecta;
        }

        return iteraciones < Iteraciones || esperado.Length != BytesHash || sal.Length != BytesSal
            ? ResultadoVerificacion.CorrectaRecalcular
            : ResultadoVerificacion.Correcta;
    }

    private static byte[] Derivar(string contrasena, byte[] sal, int iteraciones, int bytes) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(contrasena), sal, iteraciones, HashAlgorithmName.SHA512, bytes);
}
