using Microsoft.AspNetCore.Http;
using SistemaReclamos.DTOs;

namespace SistemaReclamos.Services;

public interface IFlujoNgcService
{
    Task<ProcesarReclamosNgcResultadoDto> ProcesarExcelReclamosAsync(IFormFile archivo, CancellationToken cancellationToken = default);
}
