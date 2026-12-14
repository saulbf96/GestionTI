using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTI.Application.Colaboradores;
using GestionTI.Integration.Tests.Infrastructure;

namespace GestionTI.Integration.Tests.Colaboradores;

/// <summary>Permisos, CSRF y validaciones de /api/colaboradores (repositorio falso).</summary>
public sealed class ColaboradoresApiTests(GestionTIApiFactory factory) : IClassFixture<GestionTIApiFactory>
{
    private static readonly Uri Colaboradores = new("/api/colaboradores", UriKind.Relative);

    private static object Alta(string noEmpleado = "10500") => new
    {
        noEmpleado,
        nombres = "Luis Alberto",
        apellidoPaterno = "Ramírez",
        apellidoMaterno = "Torres",
        correo = "lramirez@empresa.com",
        fechaIngreso = "2026-11-24",
        idArea = 1,
        idCampana = 1,
        idPuesto = 1,
        idTipoUsuario = 1,
    };

    [Fact]
    public async Task Listar_RolConsulta_PuedeVerYPasaLosFiltros()
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var pagina = await client.GetFromJsonAsync<Pagina<ColaboradorResumenDto>>(
            new Uri("/api/colaboradores?buscar=%20filtro_lopez%20&estatus=activo&pagina=2&tamanoPagina=500", UriKind.Relative));

        Assert.NotNull(pagina);
        Assert.Single(pagina.Items);
        var filtro = Assert.Single(factory.Colaboradores.Filtros, f => f.Buscar == "filtro_lopez");
        Assert.Equal(EstatusColaborador.Activo, filtro.Estatus);
        Assert.Equal(2, filtro.Pagina);
        Assert.Equal(100, filtro.TamanoPagina);
    }

    [Fact]
    public async Task Conteos_RolConsulta_DevuelveTotalesPorEstatus()
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var conteo = await client.GetFromJsonAsync<ConteoColaboradores>(new Uri("/api/colaboradores/conteos?buscar=x", UriKind.Relative));

        Assert.Equal(new ConteoColaboradores(10, 7, 2, 1), conteo);
    }

    [Fact]
    public async Task Listar_EstatusInvalido_Responde400()
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var response = await client.GetAsync(new Uri("/api/colaboradores?estatus=BORRADO", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Obtener_NoExiste_Responde404()
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var response = await client.GetAsync(new Uri("/api/colaboradores/999", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Alta_RolConsulta_Responde403()
    {
        var client = factory.CreateClientConCsrf(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var response = await client.PostAsJsonAsync(Colaboradores, Alta());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Validar_RolConsulta_Responde403()
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var response = await client.GetAsync(new Uri("/api/colaboradores/validar?noEmpleado=1", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Alta_SinEncabezadoCsrf_Responde403()
    {
        var client = factory.CreateClientAs(@"TEST\tecnico", GestionTIApiFactory.TechnicianGroup);

        var response = await client.PostAsJsonAsync(Colaboradores, Alta());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Alta_Tecnico_Responde201ConUbicacion()
    {
        var client = factory.CreateClientConCsrf(@"TEST\tecnico", GestionTIApiFactory.TechnicianGroup);

        var response = await client.PostAsJsonAsync(Colaboradores, Alta());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/colaboradores/77", response.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);
        var creado = await response.Content.ReadFromJsonAsync<ColaboradorDto>();
        Assert.Equal(EstatusColaborador.Pendiente, creado!.Estatus);
        Assert.Equal(new DateOnly(2026, 11, 24), creado.FechaIngreso);
    }

    [Fact]
    public async Task Alta_SinDatosObligatorios_Responde400ConErrorPorCampo()
    {
        var client = factory.CreateClientConCsrf(@"TEST\tecnico", GestionTIApiFactory.TechnicianGroup);

        var response = await client.PostAsJsonAsync(Colaboradores, new { nombres = "Luis", correo = "no-es-correo" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errores = await Errores(response);
        Assert.Contains("noEmpleado", errores);
        Assert.Contains("apellidoPaterno", errores);
        Assert.Contains("idCampana", errores);
        Assert.Contains("correo", errores);
    }

    [Fact]
    public async Task Alta_NoEmpleadoDuplicado_Responde409ConElCampo()
    {
        var client = factory.CreateClientConCsrf(@"TEST\tecnico", GestionTIApiFactory.TechnicianGroup);

        var response = await client.PostAsJsonAsync(Colaboradores, Alta("DUPLICADO"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var errores = await Errores(response);
        Assert.Contains("Ya está registrado", errores["noEmpleado"][0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Validar_Tecnico_DevuelveLosProblemas()
    {
        var client = factory.CreateClientAs(@"TEST\tecnico", GestionTIApiFactory.TechnicianGroup);

        var problemas = await client.GetFromJsonAsync<List<ValidacionCampo>>(
            new Uri("/api/colaboradores/validar?noEmpleado=DUPLICADO", UriKind.Relative));

        var problema = Assert.Single(problemas!);
        Assert.Equal("noEmpleado", problema.Campo);
    }

    private static async Task<Dictionary<string, string[]>> Errores(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }
}
