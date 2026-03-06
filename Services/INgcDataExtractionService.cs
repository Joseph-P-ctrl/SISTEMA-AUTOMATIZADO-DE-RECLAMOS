using SistemaReclamos.DTOs;

namespace SistemaReclamos.Services;

public interface INgcDataExtractionService
{
    Task<NgcExtraccionResultadoDto> ExtraerLeidosYNoLeidosAsync(NgcLoginRequestDto request, CancellationToken cancellationToken = default);
}
