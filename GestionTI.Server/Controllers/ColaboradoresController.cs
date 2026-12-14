using GestionTI.Application.Colaboradores;
using GestionTI.Application.Exceptions;
using GestionTI.Application.Security;
using GestionTI.Server.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionTI.Server.Controllers;

/// <summary>
/// Colaboradores. Ver y buscar: cualquier rol (Read).
/// Alta, edición y validación en captura: Admin y Técnico (Operate).
/// </summary>
public sealed class ColaboradoresController(IColaboradorRepository colaboradores) : ApiControllerBase
{
    /// <summary>Listado paginado, p. ej. GET /api/colaboradores?buscar=lopez&amp;estatus=ACTIVO&amp;pagina=1.</summary>
    [HttpGet]
    public Task<Pagina<ColaboradorResumenDto>> Listar(
        [FromQuery] string? buscar,
        [FromQuery] string? estatus,
        [FromQuery] int? idArea,
        [FromQuery] int? idCampana,
        [FromQuery] int? idPuesto,
        CancellationToken cancellationToken,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 25)
    {
        if (estatus is not null && !EstatusColaborador.Todos.Contains(estatus.ToUpperInvariant()))
        {
            throw new DataValidationException(
                "El estatus no es válido.",
                new Dictionary<string, string[]> { ["estatus"] = ["El estatus no es válido."] },
                isConflict: false);
        }

        var filtro = new FiltroColaboradores(
            Recortar(buscar, 100), estatus?.ToUpperInvariant(), idArea, idCampana, idPuesto,
            Math.Max(pagina, 1), Math.Clamp(tamanoPagina, 1, 100));
        return colaboradores.ListarAsync(filtro, cancellationToken);
    }

    /// <summary>Totales por estatus para las pestañas, con los mismos filtros del listado.</summary>
    [HttpGet("conteos")]
    public Task<ConteoColaboradores> Contar(
        [FromQuery] string? buscar,
        [FromQuery] int? idArea,
        [FromQuery] int? idCampana,
        [FromQuery] int? idPuesto,
        CancellationToken cancellationToken) =>
        colaboradores.ContarAsync(
            new FiltroColaboradores(Recortar(buscar, 100), null, idArea, idCampana, idPuesto), cancellationToken);

    [HttpGet("{id:int}")]
    public Task<ColaboradorDto> Obtener(int id, CancellationToken cancellationToken) =>
        colaboradores.ObtenerAsync(id, cancellationToken);

    /// <summary>
    /// Revisa No. de empleado y correo mientras se captura (p. ej. "Ya está registrado a nombre de...").
    /// En edición se manda <paramref name="id"/> para no compararse consigo mismo.
    /// </summary>
    [HttpGet("validar")]
    [Authorize(Policy = AppPolicies.Operate)]
    public Task<IReadOnlyList<ValidacionCampo>> Validar(
        [FromQuery] string? noEmpleado, [FromQuery] string? correo, [FromQuery] int? id, CancellationToken cancellationToken) =>
        colaboradores.ValidarAsync(Recortar(noEmpleado, 50), Recortar(correo, 300), id, cancellationToken);

    /// <summary>Alta. El colaborador queda PENDIENTE hasta crear su cuenta de red.</summary>
    [HttpPost]
    [Authorize(Policy = AppPolicies.Operate)]
    public async Task<ActionResult<ColaboradorDto>> Crear(AltaColaboradorRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var creado = await colaboradores.InsertarAsync(request.NoEmpleado!, request.ToDatos(), cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.Operate)]
    public Task<ColaboradorDto> Actualizar(int id, GuardarColaboradorRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return colaboradores.ActualizarAsync(id, request.ToDatos(), cancellationToken);
    }

    private static string? Recortar(string? valor, int maximo) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim()[..Math.Min(valor.Trim().Length, maximo)];
}
