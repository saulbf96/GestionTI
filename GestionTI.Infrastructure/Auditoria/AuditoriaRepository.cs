using GestionTI.Application.Auditoria;
using GestionTI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestionTI.Infrastructure.Auditoria;

/// <summary>Registra peticiones con dbo.usp_Auditoria (los valores viajan como parámetros).</summary>
internal sealed class AuditoriaRepository(GestionTIDbContext db) : IAuditoriaRepository
{
    public async Task RegistrarPeticionAsync(RegistroPeticion registro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registro);

        var resultado = registro.Resultado.ToString().ToUpperInvariant();
        var codigo = (short)registro.CodigoHttp;
        var duracion = (int)Math.Min(registro.DuracionMs, int.MaxValue);

        await db.Database.ExecuteSqlAsync(
            $"""
            EXEC dbo.usp_Auditoria @Accion = 'REGISTRAR', @Tipo = 'PETICION',
                 @Modulo = {registro.Modulo}, @AccionAuditada = {registro.Metodo}, @IdRegistro = {registro.IdRegistro},
                 @Resultado = {resultado}, @Mensaje = {registro.Mensaje}, @Metodo = {registro.Metodo},
                 @Ruta = {registro.Ruta}, @CodigoHttp = {codigo}, @DuracionMs = {duracion},
                 @Usuario = {registro.Usuario}, @Roles = {registro.Roles}, @Ip = {registro.Ip},
                 @Canal = {registro.Canal}, @TraceId = {registro.TraceId}
            """,
            cancellationToken);
    }
}
