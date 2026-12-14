using GestionTI.Application.Catalogos;
using GestionTI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestionTI.Infrastructure.Catalogos;

/// <summary>
/// Acceso a catálogos por el único SP del módulo: dbo.usp_Catalogos.
/// Los valores viajan como parámetros: EF convierte cada {valor} de la cadena
/// interpolada en un SqlParameter (protección contra inyección SQL).
/// </summary>
internal sealed class CatalogoRepository(GestionTIDbContext db) : ICatalogoRepository
{
    public Task<IReadOnlyList<CatalogoDto>> ListarAsync(
        TipoCatalogo tipo, bool soloActivos, CancellationToken cancellationToken)
    {
        var catalogo = ClaveDelSp(tipo);
        return ErroresSp.EjecutarAsync<IReadOnlyList<CatalogoDto>>(async () =>
        {
            var filas = await db.Database
                .SqlQuery<CatalogoFila>(
                    $"EXEC dbo.usp_Catalogos @Accion = 'LISTAR', @Catalogo = {catalogo}, @SoloActivos = {soloActivos}")
                .ToListAsync(cancellationToken);
            return filas.ConvertAll(f => f.ToDto());
        });
    }

    /// <summary>Valor de @Catalogo que espera el SP (su lista blanca).</summary>
    private static string ClaveDelSp(TipoCatalogo tipo) => tipo switch
    {
        TipoCatalogo.Areas => "AREAS",
        TipoCatalogo.Campanas => "CAMPANAS",
        TipoCatalogo.Puestos => "PUESTOS",
        TipoCatalogo.TiposUsuario => "TIPOS_USUARIO",
        TipoCatalogo.TiposEquipo => "TIPOS_EQUIPO",
        TipoCatalogo.Marcas => "MARCAS",
        TipoCatalogo.Ubicaciones => "UBICACIONES",
        TipoCatalogo.EstatusEquipo => "ESTATUS_EQUIPO",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Catálogo no soportado."),
    };

    // Fila tal como la regresa el SP (siempre las mismas columnas en todas las acciones).
    private sealed record CatalogoFila(
        int Id, string Clave, string Nombre, string? TipoUbicacion, bool Activo, string CreadoPor,
        DateTime FechaCreacion, string? ModificadoPor, DateTime? FechaModificacion)
    {
        public CatalogoDto ToDto() => new(
            Id, Clave, Nombre, TipoUbicacion, Activo, CreadoPor,
            ComoUtc(FechaCreacion), ModificadoPor, ComoUtc(FechaModificacion));
    }

    // SQL Server guarda SYSUTCDATETIME() sin zona; se marca como UTC para que el JSON lleve "Z".
    private static DateTime ComoUtc(DateTime fecha) => DateTime.SpecifyKind(fecha, DateTimeKind.Utc);

    private static DateTime? ComoUtc(DateTime? fecha) => fecha is null ? null : ComoUtc(fecha.Value);
}
