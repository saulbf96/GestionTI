using System.Net;
using GestionTI.Application.Auditoria;
using GestionTI.Integration.Tests.Infrastructure;
using GestionTI.Server.Auditoria;

namespace GestionTI.Integration.Tests.Auditoria;

/// <summary>Toda llamada a /api queda auditada, sin excepción.</summary>
public sealed class AuditoriaPeticionesTests(GestionTIApiFactory factory) : IClassFixture<GestionTIApiFactory>
{
    [Fact]
    public async Task Consulta_QuedaAuditadaComoExito()
    {
        var client = factory.CreateClientAs(@"TEST\aud_consulta", GestionTIApiFactory.ReadOnlyGroup);

        await client.GetAsync(new Uri("/api/catalogos/marcas?soloActivos=true", UriKind.Relative));

        var r = await factory.Auditoria.EsperarAsync(x => x.Usuario == @"TEST\aud_consulta");
        Assert.Equal("CATALOGOS", r.Modulo);
        Assert.Equal("GET", r.Metodo);
        Assert.Equal("marcas", r.IdRegistro);
        Assert.Equal("/api/catalogos/marcas?soloActivos=true", r.Ruta);
        Assert.Equal(200, r.CodigoHttp);
        Assert.Equal(ResultadoAuditoria.Exito, r.Resultado);
        Assert.Equal("ReadOnly", r.Roles);
        Assert.Equal("WEB", r.Canal);
        Assert.False(string.IsNullOrEmpty(r.TraceId));
    }

    [Fact]
    public async Task AccesoDenegado_QuedaAuditado()
    {
        var client = factory.CreateClientAs(@"TEST\aud_sinpermiso", @"TEST\Otro_Grupo");

        await client.GetAsync(new Uri("/api/colaboradores", UriKind.Relative));

        var r = await factory.Auditoria.EsperarAsync(x => x.Usuario == @"TEST\aud_sinpermiso");
        Assert.Equal(403, r.CodigoHttp);
        Assert.Equal(ResultadoAuditoria.Denegado, r.Resultado);
    }

    [Fact]
    public async Task SinSesion_QuedaAuditadoComoAnonimo()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/colaboradores?buscar=aud_anonimo", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var r = await factory.Auditoria.EsperarAsync(x => x.Ruta.Contains("aud_anonimo", StringComparison.Ordinal));
        Assert.Equal("ANONIMO", r.Usuario);
        Assert.Equal(ResultadoAuditoria.Denegado, r.Resultado);
    }


    [Fact]
    public async Task Rechazo_QuedaAuditadoConElMensaje()
    {
        var client = factory.CreateClientAs(@"TEST\aud_rechazo", GestionTIApiFactory.ReadOnlyGroup);

        await client.GetAsync(new Uri("/api/colaboradores/999", UriKind.Relative));

        var r = await factory.Auditoria.EsperarAsync(x => x.Usuario == @"TEST\aud_rechazo");
        Assert.Equal(404, r.CodigoHttp);
        Assert.Equal(ResultadoAuditoria.Rechazado, r.Resultado);
        Assert.Equal("El colaborador no existe.", r.Mensaje);
    }

   

    [Fact]
    public async Task AppAndroid_SeAuditaConCanalApp()
    {
        var client = factory.CreateClientAs(@"TEST\aud_android", GestionTIApiFactory.ReadOnlyGroup);
        client.DefaultRequestHeaders.Add(ContextoUsuarioHttp.CanalHeader, "APP");

        await client.GetAsync(new Uri("/api/session", UriKind.Relative));

        var r = await factory.Auditoria.EsperarAsync(x => x.Usuario == @"TEST\aud_android");
        Assert.Equal("APP", r.Canal);
    }
}
