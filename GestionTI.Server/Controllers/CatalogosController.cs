using GestionTI.Application.Catalogos;
using GestionTI.Server.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace GestionTI.Server.Controllers;

/// <summary>
/// Catálogos del sistema. Consultar: cualquier rol (Read).
/// Crear, editar, activar y desactivar (siguiente parte): solo Admin (Administer).
/// </summary>
public sealed class CatalogosController(ICatalogoRepository catalogos) : ApiControllerBase
{
    /// <summary>Lista de catálogos disponibles (para el menú de la pantalla).</summary>
    [HttpGet]
    public IReadOnlyList<CatalogoResponse> Tipos() =>
        CatalogoDefiniciones.Todas.Select(CatalogoResponse.From).ToList();

    /// <summary>Registros de un catálogo, por ejemplo GET /api/catalogos/marcas?soloActivos=true.</summary>
    [HttpGet("{tipo}")]
    public async Task<IReadOnlyList<CatalogoDto>> Listar(
        string tipo, [FromQuery] bool soloActivos, CancellationToken cancellationToken)
    {
        var definicion = CatalogoDefiniciones.ObtenerPorRuta(tipo);
        return await catalogos.ListarAsync(definicion.Tipo, soloActivos, cancellationToken);
    }
}
