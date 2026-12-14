using System.Collections.Concurrent;
using GestionTI.Application.Catalogos;

namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>
/// Catálogos en memoria: regresa un registro con el nombre del catálogo pedido
/// y guarda cada llamada para verificar qué parámetros llegaron.
/// </summary>
public sealed class FakeCatalogoRepository : ICatalogoRepository
{
    private readonly ConcurrentQueue<(TipoCatalogo Tipo, bool SoloActivos)> _llamadas = new();

    public IReadOnlyCollection<(TipoCatalogo Tipo, bool SoloActivos)> Llamadas => _llamadas.ToArray();

    public Task<IReadOnlyList<CatalogoDto>> ListarAsync(
        TipoCatalogo tipo, bool soloActivos, CancellationToken cancellationToken)
    {
        _llamadas.Enqueue((tipo, soloActivos));
        IReadOnlyList<CatalogoDto> filas =
        [
            new(1, "PRUEBA", tipo.ToString(), null, true, "SISTEMA", new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc), null, null),
        ];
        return Task.FromResult(filas);
    }
}
