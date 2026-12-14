namespace GestionTI.Application.Exceptions;

/// <summary>
/// Datos que no cumplen las reglas (400) o que chocan con otro registro (409, p. ej. No. de
/// empleado repetido). <see cref="Errors"/> indica el campo para marcarlo en la pantalla;
/// la llave "" son errores generales.
/// </summary>
public class DataValidationException : Exception
{
    public DataValidationException()
        : this("Los datos no son válidos.", new Dictionary<string, string[]>(), isConflict: false)
    {
    }

    public DataValidationException(string message)
        : this(message, new Dictionary<string, string[]>(), isConflict: false)
    {
    }

    public DataValidationException(string message, Exception innerException)
        : base(message, innerException)
    {
        Errors = new Dictionary<string, string[]>();
    }

    public DataValidationException(string message, IReadOnlyDictionary<string, string[]> errors, bool isConflict)
        : base(message)
    {
        Errors = errors;
        IsConflict = isConflict;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    /// <summary>true = conflicto con otro registro (409); false = dato inválido (400).</summary>
    public bool IsConflict { get; }
}
