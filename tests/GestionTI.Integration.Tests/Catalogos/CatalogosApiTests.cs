using System.Net;
using System.Net.Http.Json;
using GestionTI.Application.Catalogos;
using GestionTI.Integration.Tests.Infrastructure;
using GestionTI.Server.Contracts;

namespace GestionTI.Integration.Tests.Catalogos;

/// <summary>Seguridad y rutas de /api/catalogos (con catálogos falsos, sin base de datos
/// pruebas,de seguridad de la api
/// .</summary>
public sealed class CatalogosApiTests(GestionTIApiFactory factory) : IClassFixture<GestionTIApiFactory>
{
    private HttpClient Consulta() => factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

    [Fact]
    public async Task Catalogos_SinIniciarSesion_Responde401()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/catalogos/marcas", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Catalogos_UsuarioSinGrupoDeLaAplicacion_Responde403()
    {
        var client = factory.CreateClientAs(@"TEST\sinpermiso", @"TEST\Otro_Grupo");

        var response = await client.GetAsync(new Uri("/api/catalogos/marcas", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Tipos_RolConsulta_DevuelveLosOchoCatalogos()
    {
        var tipos = await Consulta().GetFromJsonAsync<List<CatalogoResponse>>(new Uri("/api/catalogos", UriKind.Relative));

        Assert.NotNull(tipos);
        Assert.Equal(8, tipos.Count);
        var ubicaciones = Assert.Single(tipos, t => t.Ruta == "ubicaciones");
        Assert.Contains("Almacén", ubicaciones.TiposUbicacion!);
        Assert.All(tipos.Where(t => t.Ruta != "ubicaciones"), t => Assert.Null(t.TiposUbicacion));
    }

    [Theory]
    [InlineData("marcas", TipoCatalogo.Marcas)]
    [InlineData("MARCAS", TipoCatalogo.Marcas)]
    [InlineData("tipos-equipo", TipoCatalogo.TiposEquipo)]
    [InlineData("estatus-equipo", TipoCatalogo.EstatusEquipo)]
    public async Task Listar_RutaValida_ConsultaElCatalogoCorrecto(string ruta, TipoCatalogo esperado)
    {
        var filas = await Consulta().GetFromJsonAsync<List<CatalogoDto>>(new Uri($"/api/catalogos/{ruta}", UriKind.Relative));

        Assert.NotNull(filas);
        Assert.Equal(esperado.ToString(), Assert.Single(filas).Nombre);
    }

    [Fact]
    public async Task Listar_SoloActivos_PasaElFiltroAlRepositorio()
    {
        var client = factory.CreateClientAs(@"TEST\filtro", GestionTIApiFactory.ReadOnlyGroup);

        await client.GetFromJsonAsync<List<CatalogoDto>>(new Uri("/api/catalogos/puestos?soloActivos=true", UriKind.Relative));

        Assert.Contains((TipoCatalogo.Puestos, true), factory.Catalogos.Llamadas);
    }



    [Theory]
    [InlineData("/api/catalogos/noexiste")]
    [InlineData("/api/catalogos/Areas%3BDROP%20TABLE%20dbo.Areas")]
    [InlineData("/api/catalogos/usp_Areas_Listar")]
    public async Task Listar_CatalogoQueNoEstaEnLaListaBlanca_Responde404(string url)
    {
        var response = await Consulta().GetAsync(new Uri(url, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
