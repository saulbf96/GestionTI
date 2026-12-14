using System.Text.Json;
using System.Text.RegularExpressions;
using GestionTI.Application.Exceptions;
using Microsoft.Data.SqlClient;

namespace GestionTI.Infrastructure.Persistence;

/// <summary>
/// Traduce los THROW de negocio de los SPs a excepciones de la aplicación:
/// 50400 → dato inválido (400), 50404 → no existe (404), 50409 → conflicto (409).
/// Los mensajes "Campo: texto" (uno por línea) se asignan a su campo para la pantalla.
/// Cualquier otro error de SQL sigue como error interno (500, sin detalles al usuario).
/// </summary>
internal static partial class ErroresSp
{
    public static async Task<T> EjecutarAsync<T>(Func<Task<T>> accion)
    {
        try
        {
            return await accion();
        }
        catch (SqlException ex) when (Traducir(ex) is { } traducida)
        {
            throw traducida;
        }
    }

    internal static Exception? Traducir(SqlException ex) => ex.Number switch
    {
        50404 => new NotFoundException(ex.Message),
        50400 => ConErrores(ex.Message, isConflict: false),
        50409 => ConErrores(ex.Message, isConflict: true),
        _ => null,
    };

    private static DataValidationException ConErrores(string mensaje, bool isConflict)
    {
        var errores = new Dictionary<string, List<string>>();
        var generales = new List<string>();
        foreach (var linea in mensaje.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var match = CampoRegex().Match(linea);
            if (match.Success)
            {
                var campo = JsonNamingPolicy.CamelCase.ConvertName(match.Groups["campo"].Value);
                if (!errores.TryGetValue(campo, out var lista))
                {
                    errores[campo] = lista = [];
                }

                lista.Add(match.Groups["texto"].Value);
            }
            else
            {
                generales.Add(linea);
            }
        }

        if (generales.Count > 0)
        {
            errores[string.Empty] = generales;
        }

        var resumen = errores.Count == 1 && generales.Count == 1
            ? generales[0]
            : isConflict ? "Hay datos que ya están registrados." : "Revisa los datos marcados.";
        return new DataValidationException(
            resumen, errores.ToDictionary(e => e.Key, e => e.Value.ToArray()), isConflict);
    }

    [GeneratedRegex(@"^(?<campo>[A-Za-z]+): (?<texto>.+)$")]
    private static partial Regex CampoRegex();
}
