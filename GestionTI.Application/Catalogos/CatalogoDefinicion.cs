namespace GestionTI.Application.Catalogos;

/// <summary>
/// Datos de un catálogo para la API y las pantallas.
/// </summary>
/// <param name="Tipo">Catálogo.</param>
/// <param name="Ruta">Nombre en la URL: /api/catalogos/{Ruta}.</param>
/// <param name="Nombre">Nombre que ve el usuario.</param>
/// <param name="Descripcion">Para qué sirve.</param>
/// <param name="UsaTipoUbicacion">true solo en Ubicaciones (campo extra).</param>
public sealed record CatalogoDefinicion(
    TipoCatalogo Tipo, string Ruta, string Nombre, string Descripcion, bool UsaTipoUbicacion = false);
