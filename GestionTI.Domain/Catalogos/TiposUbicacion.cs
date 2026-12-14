namespace GestionTI.Domain.Catalogos;

/// <summary>
/// Valores permitidos para <see cref="Ubicacion.TipoUbicacion"/>.
/// Deben coincidir con CK_Ubicaciones_TipoUbicacion de SCRIPTS\dbo.Ubicaciones.sql.
/// </summary>
public static class TiposUbicacion
{
    public const string Almacen = "Almacén";
    public const string Bodega = "Bodega";
    public const string Site = "Site";
    public const string ProveedorReparacion = "Proveedor (reparación)";
    public const string DisposicionFinal = "Disposición final";

    public static IReadOnlyList<string> Todos { get; } =
        [Almacen, Bodega, Site, ProveedorReparacion, DisposicionFinal];
}
