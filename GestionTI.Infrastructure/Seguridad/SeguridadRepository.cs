using GestionTI.Application.Seguridad;
using GestionTI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestionTI.Infrastructure.Seguridad;

/// <summary>
/// Cuentas del sistema por el único SP del módulo: dbo.usp_Seguridad.
/// Cada {valor} de la cadena interpolada viaja como SqlParameter (sin inyección SQL).
/// </summary>
internal sealed class SeguridadRepository(GestionTIDbContext db) : ISeguridadRepository
{
    public Task<CredencialUsuario?> ObtenerCredencialAsync(string usuario, CancellationToken cancellationToken) =>
        ErroresSp.EjecutarAsync(async () =>
        {
            var filas = await db.Database.SqlQuery<CredencialFila>(
                    $"EXEC dbo.usp_Seguridad @Accion = 'OBTENER_CREDENCIAL', @Login = {usuario}")
                .ToListAsync(cancellationToken);
            return filas.Count == 1 ? filas[0].ToDto() : null;
        });

    public Task RegistrarAccesoAsync(int id, string usuario, bool exito, string? nuevoHash, CancellationToken cancellationToken) =>
        ErroresSp.EjecutarAsync(async () =>
        {
            await db.Database.SqlQuery<AccesoFila>(
                    $"""
                    EXEC dbo.usp_Seguridad @Accion = 'REGISTRAR_ACCESO', @Id = {id}, @Exito = {exito},
                         @NuevoHash = {nuevoHash}, @Usuario = {usuario}
                    """)
                .ToListAsync(cancellationToken);
            return true;
        });

    public Task<SesionUsuario?> ObtenerSesionAsync(int id, CancellationToken cancellationToken) =>
        ErroresSp.EjecutarAsync(async () =>
        {
            var filas = await db.Database.SqlQuery<SesionUsuario>(
                    $"EXEC dbo.usp_Seguridad @Accion = 'OBTENER_SESION', @Id = {id}")
                .ToListAsync(cancellationToken);
            return filas.Count == 1 ? filas[0] : null;
        });

    public Task<SesionUsuario> CambiarContrasenaAsync(int id, string usuario, string nuevoHash, CancellationToken cancellationToken) =>
        ErroresSp.EjecutarAsync(async () =>
        {
            var filas = await db.Database.SqlQuery<SesionUsuario>(
                    $"""
                    EXEC dbo.usp_Seguridad @Accion = 'CAMBIAR_CONTRASENA', @Id = {id}, @NuevoHash = {nuevoHash},
                         @Usuario = {usuario}
                    """)
                .ToListAsync(cancellationToken);
            return filas[0];
        });

    // Filas tal como las regresa el SP (EF exige que existan todas las columnas).
    private sealed record CredencialFila(
        int Id, string Usuario, string NombreCompleto, string Rol, string HashContrasena,
        bool DebeCambiarContrasena, DateTime? BloqueadoHasta, bool Activo, Guid SelloSeguridad)
    {
        public CredencialUsuario ToDto() => new(
            Id, Usuario, NombreCompleto, Rol, HashContrasena, DebeCambiarContrasena,
            BloqueadoHasta is null ? null : DateTime.SpecifyKind(BloqueadoHasta.Value, DateTimeKind.Utc),
            Activo, SelloSeguridad);
    }

    private sealed record AccesoFila(byte IntentosFallidos, DateTime? BloqueadoHasta);
}
