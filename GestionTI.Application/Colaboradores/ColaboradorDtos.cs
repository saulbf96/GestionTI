namespace GestionTI.Application.Colaboradores;

/// <summary>Estatus del colaborador en la base de datos.</summary>
public static class EstatusColaborador
{
    public const string Pendiente = "PENDIENTE";
    public const string Activo = "ACTIVO";
    public const string Inactivo = "INACTIVO";

    public static IReadOnlyList<string> Todos { get; } = [Pendiente, Activo, Inactivo];
}

/// <summary>Filtros del listado. <see cref="TamanoPagina"/> máximo 100.</summary>
public sealed record FiltroColaboradores(
    string? Buscar, string? Estatus, int? IdArea, int? IdCampana, int? IdPuesto, int Pagina = 1, int TamanoPagina = 25);

/// <summary>Totales por estatus (pestañas del listado) con los mismos filtros, sin el de estatus.</summary>
public sealed record ConteoColaboradores(int Todos, int Activos, int Pendientes, int Inactivos);

/// <summary>Una página de resultados.</summary>
public sealed record Pagina<T>(IReadOnlyList<T> Items, int Total, int NumeroPagina, int TamanoPagina);

/// <summary>Fila del listado de colaboradores.</summary>
public sealed record ColaboradorResumenDto(
    int Id, string NoEmpleado, string Nombres, string ApellidoPaterno, string? ApellidoMaterno,
    string? Correo, DateOnly FechaIngreso, string Estatus, string? UsuarioAD,
    string Area, string Campana, string Puesto, string TipoUsuario);

/// <summary>Ficha completa del colaborador. Fechas de auditoría en UTC.</summary>
public sealed record ColaboradorDto(
    int Id, string NoEmpleado, string Nombres, string ApellidoPaterno, string? ApellidoMaterno,
    string? Correo, DateOnly FechaIngreso, string Estatus, string? UsuarioAD,
    int IdArea, string Area, int IdCampana, string Campana, int IdPuesto, string Puesto,
    int IdTipoUsuario, string TipoUsuario, int? IdJefeDirecto, string? JefeDirecto,
    string CreadoPor, DateTime FechaCreacion, string? ModificadoPor, DateTime? FechaModificacion);

/// <summary>Datos que se capturan en el alta o la edición (el No. de empleado solo en el alta).</summary>
public sealed record DatosColaborador(
    string Nombres, string ApellidoPaterno, string? ApellidoMaterno, string? Correo, DateOnly FechaIngreso,
    int IdArea, int IdCampana, int IdPuesto, int IdTipoUsuario, int? IdJefeDirecto);

/// <summary>Problema encontrado al validar mientras se captura (campo en camelCase).</summary>
public sealed record ValidacionCampo(string Campo, string Mensaje);
