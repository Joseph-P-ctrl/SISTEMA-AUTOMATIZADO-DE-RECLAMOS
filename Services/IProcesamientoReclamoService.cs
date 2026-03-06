using SistemaReclamos.DTOs;
using SistemaReclamos.Models;

namespace SistemaReclamos.Services;

public interface IProcesamientoReclamoService
{
    Task<Reclamo> RegistrarReclamoAsync(RegistrarReclamoDto dto, CancellationToken cancellationToken = default);
    Task<EvaluacionResultadoDto> EvaluarReclamoAutomaticamenteAsync(int reclamoId, CancellationToken cancellationToken = default);
    Task<ReclamoResultadoDto?> ObtenerResultadoAsync(int reclamoId, bool incluirPdf = false, CancellationToken cancellationToken = default);
    Task<byte[]?> GenerarResultadoExcelAsync(int reclamoId, CancellationToken cancellationToken = default);
    Task<byte[]> GenerarMetricasExcelAsync(CancellationToken cancellationToken = default);
    Task<MetricasReclamosDto> ObtenerMetricasAsync(CancellationToken cancellationToken = default);
}
