using GestionTI.Application.Exceptions;

namespace GestionTI.Application.Catalogos;

/// <summary>
/// Lista fija de catálogos. La ruta de la URL solo se acepta si está aquí
/// (lista blanca), así nunca llega texto del usuario a la base de datos como nombre de objeto.
/// </summary>
public static class CatalogoDefiniciones
{
    public static IReadOnlyList<CatalogoDefinicion> Todas { get; } =
    [
        new(TipoCatalogo.Areas, "areas", "Áreas", "Áreas de la empresa (Operaciones, TI, RH...)."),
        new(TipoCatalogo.Campanas, "campanas", "Campañas", "Campañas o clientes en los que trabajan los colaboradores."),
        new(TipoCatalogo.Puestos, "puestos", "Puestos", "Puestos de los colaboradores."),
        new(TipoCatalogo.TiposUsuario, "tipos-usuario", "Tipos de usuario", "Interno, externo, temporal..."),
        new(TipoCatalogo.TiposEquipo, "tipos-equipo", "Tipos de equipo", "Laptop, monitor, diadema..."),
        new(TipoCatalogo.Marcas, "marcas", "Marcas", "Marcas de los equipos."),
        new(TipoCatalogo.Ubicaciones, "ubicaciones", "Ubicaciones", "Dónde está un equipo que no está asignado.", UsaTipoUbicacion: true),
        new(TipoCatalogo.EstatusEquipo, "estatus-equipo", "Estatus de equipo", "Disponible, asignado, en reparación, baja..."),
    ];

    private static readonly Dictionary<string, CatalogoDefinicion> PorRuta =
        Todas.ToDictionary(d => d.Ruta, StringComparer.OrdinalIgnoreCase);

    /// <summary>Busca un catálogo por su ruta; si no existe lanza <see cref="NotFoundException"/> (404).</summary>
    public static CatalogoDefinicion ObtenerPorRuta(string ruta) =>
        ruta is not null && PorRuta.TryGetValue(ruta, out var definicion)
            ? definicion
            : throw new NotFoundException("El catálogo solicitado no existe.");
}
