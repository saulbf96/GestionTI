namespace GestionTI.Application.Colaboradores;

/// <summary>
/// Colaboradores. La implementación usa solo dbo.usp_Colaboradores (uno para todo el
/// módulo) con parámetros; el SP valida las reglas y audita los cambios.
/// </summary>
public interface IColaboradorRepository
{
    Task<Pagina<ColaboradorResumenDto>> ListarAsync(FiltroColaboradores filtro, CancellationToken cancellationToken);

    /// <summary>Totales por estatus; ignora <see cref="FiltroColaboradores.Estatus"/> y la paginación.</summary>
    Task<ConteoColaboradores> ContarAsync(FiltroColaboradores filtro, CancellationToken cancellationToken);

    /// <summary>Lanza NotFoundException si no existe.</summary>
    Task<ColaboradorDto> ObtenerAsync(int id, CancellationToken cancellationToken);

    /// <summary>Revisa No. de empleado y correo mientras se captura; lista vacía = todo bien.</summary>
    Task<IReadOnlyList<ValidacionCampo>> ValidarAsync(
        string? noEmpleado, string? correo, int? id, CancellationToken cancellationToken);

    Task<ColaboradorDto> InsertarAsync(string noEmpleado, DatosColaborador datos, CancellationToken cancellationToken);

    Task<ColaboradorDto> ActualizarAsync(int id, DatosColaborador datos, CancellationToken cancellationToken);
}
