using GestionTI.Application.Seguridad;
using GestionTI.Integration.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTI.Integration.Tests.Seguridad;

public sealed class HasherYPoliticaTests(GestionTIApiFactory factory) : IClassFixture<GestionTIApiFactory>
{
    private IHasherContrasenas Hasher => factory.Services.GetRequiredService<IHasherContrasenas>();

    [Fact]
    public void Hash_UsaPbkdf2Sha512ConSalDistintaCadaVez()
    {
        var a = Hasher.Calcular("MiClave2026Segura");
        var b = Hasher.Calcular("MiClave2026Segura");

        Assert.StartsWith("PBKDF2-SHA512$210000$", a, StringComparison.Ordinal);
        Assert.NotEqual(a, b);
        Assert.DoesNotContain("MiClave2026Segura", a, StringComparison.Ordinal);
        Assert.Equal(ResultadoVerificacion.Correcta, Hasher.Verificar(a, "MiClave2026Segura"));
        Assert.Equal(ResultadoVerificacion.Incorrecta, Hasher.Verificar(a, "miclave2026segura"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("texto-plano")]
    [InlineData("PBKDF2-SHA512$abc$AAAA$AAAA")]
    [InlineData("PBKDF2-SHA512$210000$no-es-base64$AAAA")]
    public void Verificar_HashMalFormado_EsIncorrecto(string hash) =>
        Assert.Equal(ResultadoVerificacion.Incorrecta, Hasher.Verificar(hash, "lo-que-sea"));

    [Fact]
    public void Verificar_HashConMenosIteraciones_PideRecalcular()
    {
        // Mismo algoritmo con 100,000 iteraciones (calculado aparte).
        var sal = new byte[16];
        var clave = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            "Vieja2020Clave"u8.ToArray(), sal, 100_000, System.Security.Cryptography.HashAlgorithmName.SHA512, 32);
        var hash = $"PBKDF2-SHA512$100000${Convert.ToBase64String(sal)}${Convert.ToBase64String(clave)}";

        Assert.Equal(ResultadoVerificacion.CorrectaRecalcular, Hasher.Verificar(hash, "Vieja2020Clave"));
    }

    [Theory]
    [InlineData("Corta1", "al menos 12")]
    [InlineData("SoloLetrasSinNumeros", "letras y números")]
    [InlineData("123456789012345", "letras y números")]
    [InlineData("xadminx2026Clave", "tu usuario")]
    public void Politica_RechazaContrasenasDebiles(string nueva, string fragmento) =>
        Assert.Contains(PoliticaContrasenas.Validar("admin", nueva, null), e => e.Contains(fragmento, StringComparison.Ordinal));

    [Fact]
    public void Politica_RechazaLaMismaContrasena() =>
        Assert.Contains("Debe ser distinta de la contraseña actual.", PoliticaContrasenas.Validar("admin", "Igual2026Clave", "Igual2026Clave"));

    [Fact]
    public void Politica_AceptaUnaContrasenaFuerte() =>
        Assert.Empty(PoliticaContrasenas.Validar("admin", "Plataforma2026Segura", "Otra2025"));
}
