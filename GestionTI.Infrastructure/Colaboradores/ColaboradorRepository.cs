using System.Text.Json;
using GestionTI.Application.Colaboradores;
using GestionTI.Application.Exceptions;
using GestionTI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestionTI.Infrastructure.Colaboradores;

/// <summary>
/// Colaboradores por el único SP del módulo: dbo.usp_Colaboradores.
/// Cada {valor} de la cadena interpolada viaja como SqlParameter (sin inyección SQL).
/// </summary>
internal sealed class ColaboradorRepository(GestionTIDbContext db) : IColaboradorRepository
{
    public Task<Pagina<ColaboradorResumenDto>> ListarAsync(FiltroColaboradores filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        return ErroresSp.EjecutarAsync(async () =>
        {
            var filas = await db.Database.SqlQuery<ResumenFila>(
                    $"""
                    EXEC dbo.usp_Colaboradores @Accion = 'LISTAR', @Buscar = {filtro.Buscar}, @Estatus = {filtro.Estatus},
                         @IdArea = {filtro.IdArea}, @IdCampana = {filtro.IdCampana}, @IdPuesto = {filtro.IdPuesto},
                         @Pagina = {filtro.Pagina}, @TamanoPagina = {filtro.TamanoPagina}
                    """)
                .ToListAsync(cancellationToken);

            var tamano = Math.Clamp(filtro.TamanoPagina, 1, 100);
            return new Pagina<ColaboradorResumenDto>(
                filas.ConvertAll(f => f.ToDto()), filas.Count > 0 ? filas[0].TotalRegistros : 0, Math.Max(filtro.Pagina, 1), tamano);
        });
    }

    public Task<ConteoColaboradores> ContarAsync(FiltroColaboradores filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);

        return ErroresSp.EjecutarAsync(async () =>
        {
            var filas = await db.Database.SqlQuery<ConteoColaboradores>(
                    $"""
                    EXEC dbo.usp_Colaboradores @Accion = 'CONTAR', @Buscar = {filtro.Buscar},
                         @IdArea = {filtro.IdArea}, @IdCampana = {filtro.IdCampana}, @IdPuesto = {filtro.IdPuesto}
                    """)
                .ToListAsync(cancellationToken);
            return filas.Count == 1 ? filas[0] : new ConteoColaboradores(0, 0, 0, 0);
        });
    }

    public Task<ColaboradorDto> ObtenerAsync(int id, CancellationToken cancellationToken) =>
        Ficha($"EXEC dbo.usp_Colaboradores @Accion = 'OBTENER', @Id = {id}", cancellationToken);

    public Task<IReadOnlyList<ValidacionCampo>> ValidarAsync(
        string? noEmpleado, string? correo, int? id, CancellationToken cancellationToken) =>
        ErroresSp.EjecutarAsync<IReadOnlyList<ValidacionCampo>>(async () =>
        {
            var filas = await db.Database.SqlQuery<ValidacionFila>(
                    $"EXEC dbo.usp_Colaboradores @Accion = 'VALIDAR', @NoEmpleado = {noEmpleado}, @Correo = {correo}, @Id = {id}")
                .ToListAsync(cancellationToken);
            return filas.ConvertAll(f => new ValidacionCampo(JsonNamingPolicy.CamelCase.ConvertName(f.Campo), f.Mensaje));
        });

    public Task<ColaboradorDto> InsertarAsync(string noEmpleado, DatosColaborador datos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return Ficha(
            $"""
            EXEC dbo.usp_Colaboradores @Accion = 'INSERTAR', @NoEmpleado = {noEmpleado},
                 @Nombres = {datos.Nombres}, @ApellidoPaterno = {datos.ApellidoPaterno}, @ApellidoMaterno = {datos.ApellidoMaterno},
                 @Correo = {datos.Correo}, @FechaIngreso = {datos.FechaIngreso}, @IdArea = {datos.IdArea},
                 @IdCampana = {datos.IdCampana}, @IdPuesto = {datos.IdPuesto}, @IdTipoUsuario = {datos.IdTipoUsuario},
                 @IdJefeDirecto = {datos.IdJefeDirecto}
            """,
            cancellationToken);
    }

    public Task<ColaboradorDto> ActualizarAsync(int id, DatosColaborador datos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return Ficha(
            $"""
            EXEC dbo.usp_Colaboradores @Accion = 'ACTUALIZAR', @Id = {id},
                 @Nombres = {datos.Nombres}, @ApellidoPaterno = {datos.ApellidoPaterno}, @ApellidoMaterno = {datos.ApellidoMaterno},
                 @Correo = {datos.Correo}, @FechaIngreso = {datos.FechaIngreso}, @IdArea = {datos.IdArea},
                 @IdCampana = {datos.IdCampana}, @IdPuesto = {datos.IdPuesto}, @IdTipoUsuario = {datos.IdTipoUsuario},
                 @IdJefeDirecto = {datos.IdJefeDirecto}
            """,
            cancellationToken);
    }

    private Task<ColaboradorDto> Ficha(FormattableString sql, CancellationToken cancellationToken) =>
        ErroresSp.EjecutarAsync(async () =>
        {
            var filas = await db.Database.SqlQuery<FichaFila>(sql).ToListAsync(cancellationToken);
            return filas.Count == 1
                ? filas[0].ToDto()
                : throw new NotFoundException("El colaborador no existe.");
        });

    // Filas tal como las regresa el SP (EF exige que existan todas las columnas).
    private sealed record ResumenFila(
        int Id, string NoEmpleado, string Nombres, string ApellidoPaterno, string? ApellidoMaterno,
        string? Correo, DateOnly FechaIngreso, string Estatus, string? UsuarioAD,
        string Area, string Campana, string Puesto, string TipoUsuario, int TotalRegistros)
    {
        public ColaboradorResumenDto ToDto() => new(
            Id, NoEmpleado, Nombres, ApellidoPaterno, ApellidoMaterno, Correo, FechaIngreso, Estatus, UsuarioAD,
            Area, Campana, Puesto, TipoUsuario);
    }

    private sealed record FichaFila(
        int Id, string NoEmpleado, string Nombres, string ApellidoPaterno, string? ApellidoMaterno,
        string? Correo, DateOnly FechaIngreso, string Estatus, string? UsuarioAD,
        int IdArea, string Area, int IdCampana, string Campana, int IdPuesto, string Puesto,
        int IdTipoUsuario, string TipoUsuario, int? IdJefeDirecto, string? JefeDirecto,
        string CreadoPor, DateTime FechaCreacion, string? ModificadoPor, DateTime? FechaModificacion)
    {
        public ColaboradorDto ToDto() => new(
            Id, NoEmpleado, Nombres, ApellidoPaterno, ApellidoMaterno, Correo, FechaIngreso, Estatus, UsuarioAD,
            IdArea, Area, IdCampana, Campana, IdPuesto, Puesto, IdTipoUsuario, TipoUsuario, IdJefeDirecto, JefeDirecto,
            CreadoPor, DateTime.SpecifyKind(FechaCreacion, DateTimeKind.Utc), ModificadoPor,
            FechaModificacion is null ? null : DateTime.SpecifyKind(FechaModificacion.Value, DateTimeKind.Utc));
    }

    private sealed record ValidacionFila(string Campo, string Mensaje);
}
