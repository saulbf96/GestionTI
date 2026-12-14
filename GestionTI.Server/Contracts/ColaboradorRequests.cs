using System.ComponentModel.DataAnnotations;
using GestionTI.Application.Colaboradores;

namespace GestionTI.Server.Contracts;

/// <summary>
/// Datos de la pantalla de alta/edición. Primera validación en la API (tamaños y
/// obligatorios); el SP vuelve a validar todo, incluidas las reglas de negocio.
/// </summary>
public record GuardarColaboradorRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede tener más de 100 caracteres.")]
    public string? Nombres { get; init; }

    [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
    [StringLength(100, ErrorMessage = "El apellido paterno no puede tener más de 100 caracteres.")]
    public string? ApellidoPaterno { get; init; }

    [StringLength(100, ErrorMessage = "El apellido materno no puede tener más de 100 caracteres.")]
    public string? ApellidoMaterno { get; init; }

    [StringLength(254, ErrorMessage = "El correo no puede tener más de 254 caracteres.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    public string? Correo { get; init; }

    [Required(ErrorMessage = "La fecha de ingreso es obligatoria.")]
    public DateOnly? FechaIngreso { get; init; }

    [Required(ErrorMessage = "El área es obligatoria.")]
    [Range(1, int.MaxValue, ErrorMessage = "El área es obligatoria.")]
    public int? IdArea { get; init; }

    [Required(ErrorMessage = "La campaña es obligatoria.")]
    [Range(1, int.MaxValue, ErrorMessage = "La campaña es obligatoria.")]
    public int? IdCampana { get; init; }

    [Required(ErrorMessage = "El puesto es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El puesto es obligatorio.")]
    public int? IdPuesto { get; init; }

    [Required(ErrorMessage = "El tipo de usuario es obligatorio.")]
    [Range(1, int.MaxValue, ErrorMessage = "El tipo de usuario es obligatorio.")]
    public int? IdTipoUsuario { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "El jefe directo no es válido.")]
    public int? IdJefeDirecto { get; init; }

    public DatosColaborador ToDatos() => new(
        Nombres!, ApellidoPaterno!, ApellidoMaterno, string.IsNullOrWhiteSpace(Correo) ? null : Correo,
        FechaIngreso!.Value, IdArea!.Value, IdCampana!.Value, IdPuesto!.Value, IdTipoUsuario!.Value, IdJefeDirecto);
}

/// <summary>Alta: además de los datos, el No. de empleado (no se puede cambiar después).</summary>
public sealed record AltaColaboradorRequest : GuardarColaboradorRequest
{
    [Required(ErrorMessage = "El No. de empleado es obligatorio.")]
    [StringLength(20, ErrorMessage = "El No. de empleado no puede tener más de 20 caracteres.")]
    [RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "El No. de empleado solo puede tener letras sin acento, números y guion (-).")]
    public string? NoEmpleado { get; init; }
}
