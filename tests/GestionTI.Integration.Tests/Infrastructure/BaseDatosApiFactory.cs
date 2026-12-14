namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>
/// API en memoria contra una base de datos REAL de pruebas: LocalDB\GestionTI_Pruebas,
/// creada con GESTION_TI\SCRIPTS\_EjecutarTodo.sql (no se usa la de desarrollo para no
/// llenarla de datos de prueba; la auditoría no se puede borrar). En otro equipo o en el
/// pipeline, usar la variable de entorno GESTIONTI_TEST_DB con otra cadena de conexión.
/// </summary>
public sealed class BaseDatosApiFactory : GestionTIApiFactory
{
    public static string Conexion { get; } =
        Environment.GetEnvironmentVariable("GESTIONTI_TEST_DB")
        ?? @"Server=(localdb)\MSSQLLocalDB;Database=GestionTI_Pruebas;Integrated Security=true;TrustServerCertificate=true";

    protected override string? ConnectionString => Conexion;
}
