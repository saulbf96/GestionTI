using System.Collections.Concurrent;
using GestionTI.Application.Colaboradores;
using GestionTI.Application.Exceptions;

namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>
/// Colaboradores en memoria. "DUPLICADO" como No. de empleado simula el 409 del SP;
/// el Id 999 simula un colaborador que no existe.
/// </summary>
public sealed class FakeColaboradorRepository : IColaboradorRepository
{
    private readonly ConcurrentQueue<FiltroColaboradores> _filtros = new();

    public IReadOnlyCollection<FiltroColaboradores> Filtros => _filtros.ToArray();

    public Task<Pagina<ColaboradorResumenDto>> ListarAsync(FiltroColaboradores filtro, CancellationToken cancellationToken)
    {
        _filtros.Enqueue(filtro);
        IReadOnlyList<ColaboradorResumenDto> items =
        [
            new(1, "10452", "María", "López", "Hernández", "mlopez@empresa.com", new DateOnly(2026, 11, 3),
                EstatusColaborador.Activo, "mlopez", "Operaciones", "Palacio", "Ejecutiva de atención", "Operativo"),
        ];
        return Task.FromResult(new Pagina<ColaboradorResumenDto>(items, 1, filtro.Pagina, filtro.TamanoPagina));
    }

    public Task<ConteoColaboradores> ContarAsync(FiltroColaboradores filtro, CancellationToken cancellationToken) =>
        Task.FromResult(new ConteoColaboradores(10, 7, 2, 1));

    public Task<ColaboradorDto> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        id == 999 ? throw new NotFoundException("El colaborador no existe.") : Task.FromResult(Ficha(id, "10452", null));

    public Task<IReadOnlyList<ValidacionCampo>> ValidarAsync(
        string? noEmpleado, string? correo, int? id, CancellationToken cancellationToken)
    {
        IReadOnlyList<ValidacionCampo> errores = noEmpleado == "DUPLICADO"
            ? [new ValidacionCampo("noEmpleado", "Ya está registrado a nombre de María López Hernández.")]
            : [];
        return Task.FromResult(errores);
    }

    public Task<ColaboradorDto> InsertarAsync(string noEmpleado, DatosColaborador datos, CancellationToken cancellationToken)
    {
        if (noEmpleado == "DUPLICADO")
        {
            throw new DataValidationException(
                "Hay datos que ya están registrados.",
                new Dictionary<string, string[]> { ["noEmpleado"] = ["Ya está registrado a nombre de María López Hernández."] },
                isConflict: true);
        }

        return Task.FromResult(Ficha(77, noEmpleado, datos));
    }

    public Task<ColaboradorDto> ActualizarAsync(int id, DatosColaborador datos, CancellationToken cancellationToken) =>
        id == 999 ? throw new NotFoundException("El colaborador no existe.") : Task.FromResult(Ficha(id, "10452", datos));

    private static ColaboradorDto Ficha(int id, string noEmpleado, DatosColaborador? d) => new(
        id, noEmpleado, d?.Nombres ?? "María", d?.ApellidoPaterno ?? "López", d?.ApellidoMaterno, d?.Correo,
        d?.FechaIngreso ?? new DateOnly(2026, 11, 3), EstatusColaborador.Pendiente, null,
        d?.IdArea ?? 1, "Operaciones", d?.IdCampana ?? 1, "Palacio", d?.IdPuesto ?? 1, "Ejecutiva de atención",
        d?.IdTipoUsuario ?? 1, "Operativo", d?.IdJefeDirecto, null,
        @"TEST\jperez", new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc), null, null);
}
