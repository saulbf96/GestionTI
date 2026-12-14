namespace GestionTI.Application.Catalogos;

/// <summary>
/// Acceso a los catálogos. La implementación solo usa el stored procedure
/// dbo.usp_Catalogos (uno para todo el módulo) con parámetros.
/// </summary>
public interface ICatalogoRepository
{
    /// <summary>
    /// Lista un catálogo. <paramref name="soloActivos"/> = true para combos;
    /// false para la pantalla de administración (incluye inactivos).
    /// </summary>
    Task<IReadOnlyList<CatalogoDto>> ListarAsync(TipoCatalogo tipo, bool soloActivos, CancellationToken cancellationToken);
}
