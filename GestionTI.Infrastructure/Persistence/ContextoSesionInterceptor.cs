using System.Data;
using System.Data.Common;
using GestionTI.Application.Auditoria;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GestionTI.Infrastructure.Persistence;

/// <summary>
/// Antes de cada comando envía a SQL Server quién hace la petición (SESSION_CONTEXT
/// GTI_Usuario, GTI_Roles, GTI_Ip, GTI_Canal, GTI_TraceId). Va en el mismo lote del
/// comando (sin viajes extra a la base) y con parámetros, nunca concatenado.
/// Los SPs lo leen para registrar la auditoría con el usuario real.
/// </summary>
internal sealed class ContextoSesionInterceptor(IContextoUsuario contexto) : DbCommandInterceptor
{
    private const string Prefijo =
        "EXEC sys.sp_set_session_context @key = N'GTI_Usuario', @value = @gti_usuario;\n" +
        "EXEC sys.sp_set_session_context @key = N'GTI_Roles', @value = @gti_roles;\n" +
        "EXEC sys.sp_set_session_context @key = N'GTI_Ip', @value = @gti_ip;\n" +
        "EXEC sys.sp_set_session_context @key = N'GTI_Canal', @value = @gti_canal;\n" +
        "EXEC sys.sp_set_session_context @key = N'GTI_TraceId', @value = @gti_traceid;\n";

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Aplicar(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Aplicar(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Aplicar(command);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Aplicar(command);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Aplicar(command);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Aplicar(command);
        return ValueTask.FromResult(result);
    }

    private void Aplicar(DbCommand command)
    {
        if (command.Parameters.Contains("@gti_usuario"))
        {
            return;
        }

#pragma warning disable CA2100 // El prefijo es texto fijo; los valores viajan como parámetros.
        command.CommandText = Prefijo + command.CommandText;
#pragma warning restore CA2100
        Agregar(command, "@gti_usuario", contexto.Usuario, 150);
        Agregar(command, "@gti_roles", contexto.Roles, 100);
        Agregar(command, "@gti_ip", contexto.Ip, 45);
        Agregar(command, "@gti_canal", contexto.Canal, 10);
        Agregar(command, "@gti_traceid", contexto.TraceId, 64);
    }

    private static void Agregar(DbCommand command, string nombre, string? valor, int tamano)
    {
        var parametro = command.CreateParameter();
        parametro.ParameterName = nombre;
        parametro.DbType = DbType.String;
        parametro.Size = tamano;
        parametro.Value = valor is null ? DBNull.Value : valor.Length > tamano ? valor[..tamano] : valor;
        command.Parameters.Add(parametro);
    }
}
