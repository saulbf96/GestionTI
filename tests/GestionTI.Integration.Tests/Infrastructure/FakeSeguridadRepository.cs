using System.Collections.Concurrent;
using GestionTI.Application.Seguridad;

namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>Cuentas del sistema en memoria. Replica el bloqueo de dbo.usp_Seguridad (5 fallos = 15 min).</summary>
public sealed class FakeSeguridadRepository : ISeguridadRepository
{
    private readonly ConcurrentDictionary<string, CredencialUsuario> _cuentas = new();
    private readonly ConcurrentDictionary<int, int> _fallos = new();

    public ConcurrentQueue<(string Usuario, bool Exito)> Accesos { get; } = new();

    public void Agregar(CredencialUsuario cuenta)
    {
        ArgumentNullException.ThrowIfNull(cuenta);
        _cuentas[cuenta.Usuario] = cuenta;
        _fallos[cuenta.Id] = 0;
    }

    public CredencialUsuario? Cuenta(string usuario) => _cuentas.GetValueOrDefault(usuario);

    public Task<CredencialUsuario?> ObtenerCredencialAsync(string usuario, CancellationToken cancellationToken) =>
        Task.FromResult(_cuentas.GetValueOrDefault(usuario));

    public Task RegistrarAccesoAsync(int id, string usuario, bool exito, string? nuevoHash, CancellationToken cancellationToken)
    {
        Accesos.Enqueue((usuario, exito));
        var cuenta = _cuentas[usuario];
        if (exito)
        {
            _fallos[id] = 0;
            _cuentas[usuario] = cuenta with { BloqueadoHasta = null, HashContrasena = nuevoHash ?? cuenta.HashContrasena };
        }
        else if (_fallos.AddOrUpdate(id, 1, (_, n) => n + 1) >= 5)
        {
            _fallos[id] = 0;
            _cuentas[usuario] = cuenta with { BloqueadoHasta = DateTime.UtcNow.AddMinutes(15) };
        }

        return Task.CompletedTask;
    }

    public Task<SesionUsuario?> ObtenerSesionAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_cuentas.Values.FirstOrDefault(c => c.Id == id)?.ToSesion());

    public Task<SesionUsuario> CambiarContrasenaAsync(int id, string usuario, string nuevoHash, CancellationToken cancellationToken)
    {
        var cuenta = _cuentas[usuario] with
        {
            HashContrasena = nuevoHash, DebeCambiarContrasena = false, SelloSeguridad = Guid.NewGuid(),
        };
        _cuentas[usuario] = cuenta;
        return Task.FromResult(cuenta.ToSesion());
    }
}
