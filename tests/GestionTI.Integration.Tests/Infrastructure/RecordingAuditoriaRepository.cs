using System.Collections.Concurrent;
using GestionTI.Application.Auditoria;

namespace GestionTI.Integration.Tests.Infrastructure;

/// <summary>Guarda en memoria las peticiones auditadas.</summary>
public sealed class RecordingAuditoriaRepository : IAuditoriaRepository
{
    private readonly ConcurrentQueue<RegistroPeticion> _registros = new();

    public IReadOnlyCollection<RegistroPeticion> Registros => _registros.ToArray();

    public Task RegistrarPeticionAsync(RegistroPeticion registro, CancellationToken cancellationToken)
    {
        _registros.Enqueue(registro);
        return Task.CompletedTask;
    }

    /// <summary>
    /// La auditoría se escribe después de enviar la respuesta; espera (máx. 5 s) a que aparezca.
    /// </summary>
    public async Task<RegistroPeticion> EsperarAsync(Func<RegistroPeticion, bool> condicion)
    {
        for (var intento = 0; intento < 100; intento++)
        {
            var registro = _registros.FirstOrDefault(condicion);
            if (registro is not null)
            {
                return registro;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("No se registró la auditoría esperada.");
    }
}
