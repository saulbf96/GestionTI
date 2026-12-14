using System.ComponentModel.DataAnnotations;

namespace GestionTI.Server.Contracts;

/// <summary>POST /api/auth/login.</summary>
public sealed record LoginRequest
{
    [Required(ErrorMessage = "Captura tu usuario.")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string? Usuario { get; init; }

    [Required(ErrorMessage = "Captura tu contraseña.")]
    [StringLength(256, ErrorMessage = "Máximo 256 caracteres.")]
    public string? Contrasena { get; init; }
}

/// <summary>POST /api/auth/cambiar-contrasena.</summary>
public sealed record CambiarContrasenaRequest
{
    [StringLength(256, ErrorMessage = "Máximo 256 caracteres.")]
    public string? ContrasenaActual { get; init; }

    [StringLength(256, ErrorMessage = "Máximo 256 caracteres.")]
    public string? NuevaContrasena { get; init; }

    [StringLength(256, ErrorMessage = "Máximo 256 caracteres.")]
    public string? Confirmacion { get; init; }
}
