using GestionTI.Application.Catalogos;

namespace GestionTI.Server.Contracts;

/// <summary>Un catálogo disponible. <see cref="TiposUbicacion"/> solo viene en Ubicaciones.</summary>
public sealed record CatalogoResponse(
    string Ruta, string Nombre, string Descripcion, IReadOnlyList<string>? TiposUbicacion)
{
    public static CatalogoResponse From(CatalogoDefinicion definicion)
    {
        ArgumentNullException.ThrowIfNull(definicion);
        return new(
            definicion.Ruta,
            definicion.Nombre,
            definicion.Descripcion,
            definicion.UsaTipoUbicacion ? GestionTI.Domain.Catalogos.TiposUbicacion.Todos : null);
    }
}
