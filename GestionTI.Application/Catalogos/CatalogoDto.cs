namespace GestionTI.Application.Catalogos;

/// <summary>
/// Un registro de catálogo tal como lo regresan los SPs. Las fechas van en UTC.
/// </summary>
public sealed record CatalogoDto(
    int Id,
    string Clave,
    string Nombre,
    string? TipoUbicacion,
    bool Activo,
    string CreadoPor,
    DateTime FechaCreacion,
    string? ModificadoPor,
    DateTime? FechaModificacion);
