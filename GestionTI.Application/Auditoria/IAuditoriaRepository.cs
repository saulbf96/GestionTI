namespace GestionTI.Application.Auditoria;

/// <summary>
/// Bitácora de auditoría (dbo.usp_Auditoria). Los cambios de datos los registran
/// los propios SPs; aquí solo se registran las peticiones a la API.
/// </summary>
public interface IAuditoriaRepository
{
    Task RegistrarPeticionAsync(RegistroPeticion registro, CancellationToken cancellationToken);
}
