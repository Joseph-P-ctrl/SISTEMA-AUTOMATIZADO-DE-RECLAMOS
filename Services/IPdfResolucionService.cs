using SistemaReclamos.Models;

namespace SistemaReclamos.Services;

public interface IPdfResolucionService
{
    Task<byte[]> GenerarResolucionAsync(Reclamo reclamo, EvaluacionReclamo evaluacion, CancellationToken cancellationToken = default);
    Task<byte[]> GenerarCartaContrasteAsync(string numeroSuministro, string clienteNombre, string direccion, DateTime fechaHoraContraste, CancellationToken cancellationToken = default);
}
