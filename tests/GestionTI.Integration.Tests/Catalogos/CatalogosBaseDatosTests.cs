using System.Net.Http.Json;
using GestionTI.Application.Catalogos;
using GestionTI.Integration.Tests.Infrastructure;

namespace GestionTI.Integration.Tests.Catalogos;

/// <summary>
/// De punta a punta: API → repositorio → dbo.usp_Catalogos real. Requiere la base con los
/// scripts aplicados (ver <see cref="BaseDatosApiFactory"/>). Solo lee datos.
/// Para omitirlas: dotnet test --filter "Categoria!=BaseDatos".
/// </summary>
[Trait("Categoria", "BaseDatos")]
public sealed class CatalogosBaseDatosTests(BaseDatosApiFactory factory) : IClassFixture<BaseDatosApiFactory>
{
    public static TheoryData<string> Rutas()
    {
        var rutas = new TheoryData<string>();
        foreach (var definicion in CatalogoDefiniciones.Todas)
        {
            rutas.Add(definicion.Ruta);
        }

        return rutas;
    }

    [Theory]
    [MemberData(nameof(Rutas))]
    public async Task Listar_CadaCatalogo_FuncionaContraElSp(string ruta)
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var filas = await client.GetFromJsonAsync<List<CatalogoDto>>(new Uri($"/api/catalogos/{ruta}", UriKind.Relative));

        Assert.NotNull(filas);
        Assert.All(filas, f => Assert.False(string.IsNullOrWhiteSpace(f.Clave)));
        Assert.All(filas, f => Assert.Equal(ruta == "ubicaciones", f.TipoUbicacion is not null));
    }

    [Fact]
    public async Task EstatusEquipo_TraeLosEstatusDelSistemaConFechaUtc()
    {
        var client = factory.CreateClientAs(@"TEST\rsalinas", GestionTIApiFactory.ReadOnlyGroup);

        var filas = await client.GetFromJsonAsync<List<CatalogoDto>>(
            new Uri("/api/catalogos/estatus-equipo?soloActivos=true", UriKind.Relative));

        Assert.NotNull(filas);
        Assert.Subset(filas.Select(f => f.Clave).ToHashSet(), new HashSet<string> { "DISPONIBLE", "ASIGNADO", "EN_REPARACION", "BAJA" });
        Assert.All(filas, f => Assert.True(f.Activo));
        Assert.All(filas, f => Assert.Equal(DateTimeKind.Utc, f.FechaCreacion.Kind));
    }
}
