using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTI.Application.Colaboradores;
using GestionTI.Integration.Tests.Infrastructure;
using Microsoft.Data.SqlClient;

namespace GestionTI.Integration.Tests.Colaboradores;

/// <summary>
/// De punta a punta contra GestionTI_Pruebas: API → dbo.usp_Colaboradores → auditoría.
/// Cada corrida usa No. de empleado nuevos (la auditoría no se borra).
/// Para omitirlas: dotnet test --filter "Categoria!=BaseDatos".
/// </summary>
[Trait("Categoria", "BaseDatos")]
public sealed class ColaboradoresBaseDatosTests(BaseDatosApiFactory factory) : IClassFixture<BaseDatosApiFactory>, IAsyncLifetime
{
    private const string Usuario = @"TEST\e2e_tecnico";
    private readonly string _corrida = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
    private int _idArea;
    private int _idCampana;
    private int _idPuesto;
    private int _idTipoUsuario;

    public async Task InitializeAsync()
    {
        // Catálogos necesarios (solo se crean si no existen).
        await using var conexion = new SqlConnection(BaseDatosApiFactory.Conexion);
        await conexion.OpenAsync();
        _idArea = await Catalogo(conexion, "AREAS", "PRB_AREA", "Área de pruebas");
        _idCampana = await Catalogo(conexion, "CAMPANAS", "PRB_CAMPANA", "Campaña de pruebas");
        _idPuesto = await Catalogo(conexion, "PUESTOS", "PRB_PUESTO", "Puesto de pruebas");
        _idTipoUsuario = await Catalogo(conexion, "TIPOS_USUARIO", "OPERATIVO", "Operativo");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private object Alta(string noEmpleado, string? correo = null, string fecha = "2026-11-24") => new
    {
        noEmpleado,
        nombres = "Luis Alberto",
        apellidoPaterno = "Prueba" + _corrida,
        apellidoMaterno = "Torres",
        correo,
        fechaIngreso = fecha,
        idArea = _idArea,
        idCampana = _idCampana,
        idPuesto = _idPuesto,
        idTipoUsuario = _idTipoUsuario,
    };

    [Fact]
    public async Task Alta_GuardaConsultaYAuditaConElUsuarioReal()
    {
        var client = factory.CreateClientConCsrf(Usuario, GestionTIApiFactory.TechnicianGroup);
        var noEmpleado = "E" + _corrida;

        var response = await client.PostAsJsonAsync(new Uri("/api/colaboradores", UriKind.Relative),
            Alta(noEmpleado, $"{noEmpleado.ToLowerInvariant()}@pruebas.local"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = (await response.Content.ReadFromJsonAsync<ColaboradorDto>())!;
        Assert.Equal(EstatusColaborador.Pendiente, creado.Estatus);
        Assert.Equal(Usuario, creado.CreadoPor);

        var ficha = await client.GetFromJsonAsync<ColaboradorDto>(new Uri($"/api/colaboradores/{creado.Id}", UriKind.Relative));
        Assert.Equal(noEmpleado, ficha!.NoEmpleado);

        var pagina = await client.GetFromJsonAsync<Pagina<ColaboradorResumenDto>>(
            new Uri($"/api/colaboradores?buscar=Prueba{_corrida}", UriKind.Relative));
        Assert.Contains(pagina!.Items, c => c.Id == creado.Id);

        var conteo = await client.GetFromJsonAsync<ConteoColaboradores>(
            new Uri($"/api/colaboradores/conteos?buscar={noEmpleado}", UriKind.Relative));
        Assert.Equal(new ConteoColaboradores(1, 0, 1, 0), conteo);

        // El SP auditó el cambio (DATOS) y la API la petición (PETICION), con el mismo TraceId.
        await using var conexion = new SqlConnection(BaseDatosApiFactory.Conexion);
        await conexion.OpenAsync();
        var (usuario, canal, traceId, valores) = await AuditoriaDatos(conexion, creado.Id);
        Assert.Equal(Usuario, usuario);
        Assert.Equal("WEB", canal);
        Assert.Contains(noEmpleado, valores, StringComparison.Ordinal);
        Assert.True(await EsperarPeticion(conexion, traceId), "Falta la auditoría de la petición con el mismo TraceId.");
    }

    [Fact]
    public async Task Alta_NoEmpleadoRepetido_Responde409ConElNombreDelDueno()
    {
        var client = factory.CreateClientConCsrf(Usuario, GestionTIApiFactory.TechnicianGroup);
        var noEmpleado = "D" + _corrida;
        await client.PostAsJsonAsync(new Uri("/api/colaboradores", UriKind.Relative), Alta(noEmpleado));

        var response = await client.PostAsJsonAsync(new Uri("/api/colaboradores", UriKind.Relative), Alta(noEmpleado));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var errores = await Errores(response);
        Assert.StartsWith("Ya está registrado a nombre de Luis Alberto Prueba", errores["noEmpleado"][0], StringComparison.Ordinal);

        var problemas = await client.GetFromJsonAsync<List<ValidacionCampo>>(
            new Uri($"/api/colaboradores/validar?noEmpleado={noEmpleado}", UriKind.Relative));
        Assert.Equal("noEmpleado", Assert.Single(problemas!).Campo);
    }

    [Fact]
    public async Task Alta_ReglaDelSp_Responde400EnElCampo()
    {
        var client = factory.CreateClientConCsrf(Usuario, GestionTIApiFactory.TechnicianGroup);

        var response = await client.PostAsJsonAsync(new Uri("/api/colaboradores", UriKind.Relative),
            Alta("F" + _corrida, fecha: "2099-01-01"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("La fecha de ingreso no es válida.", (await Errores(response))["fechaIngreso"][0]);
    }

    private static async Task<int> Catalogo(SqlConnection conexion, string catalogo, string clave, string nombre)
    {
        await using var buscar = new SqlCommand(
            "EXEC dbo.usp_Catalogos @Accion = 'LISTAR', @Catalogo = @catalogo", conexion);
        buscar.Parameters.AddWithValue("@catalogo", catalogo);
        await using (var reader = await buscar.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                if (reader.GetString(1) == clave)
                {
                    return reader.GetInt32(0);
                }
            }
        }

        await using var insertar = new SqlCommand(
            "EXEC dbo.usp_Catalogos @Accion = 'INSERTAR', @Catalogo = @catalogo, @Clave = @clave, @Nombre = @nombre", conexion);
        insertar.Parameters.AddWithValue("@catalogo", catalogo);
        insertar.Parameters.AddWithValue("@clave", clave);
        insertar.Parameters.AddWithValue("@nombre", nombre);
        return (int)(await insertar.ExecuteScalarAsync())!;
    }

    private static async Task<(string Usuario, string Canal, string TraceId, string Valores)> AuditoriaDatos(SqlConnection conexion, int id)
    {
        await using var cmd = new SqlCommand(
            """
            SELECT TOP (1) Usuario, Canal, TraceId, ValoresNuevos FROM dbo.Auditoria
            WHERE Tipo = 'DATOS' AND Modulo = 'COLABORADORES' AND Accion = 'INSERTAR' AND IdRegistro = @id
            """, conexion);
        cmd.Parameters.AddWithValue("@id", id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await using var reader = await cmd.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "El SP no registró la auditoría del alta.");
        return (reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
    }

    private static async Task<bool> EsperarPeticion(SqlConnection conexion, string traceId)
    {
        for (var intento = 0; intento < 100; intento++)
        {
            await using var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Auditoria WHERE Tipo = 'PETICION' AND TraceId = @t AND Metodo = 'POST'", conexion);
            cmd.Parameters.AddWithValue("@t", traceId);
            if ((int)(await cmd.ExecuteScalarAsync())! > 0)
            {
                return true;
            }

            await Task.Delay(50);
        }

        return false;
    }

    private static async Task<Dictionary<string, string[]>> Errores(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }
}
