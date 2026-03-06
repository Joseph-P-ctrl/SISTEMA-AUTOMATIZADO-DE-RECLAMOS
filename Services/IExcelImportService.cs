using Microsoft.AspNetCore.Http;
using SistemaReclamos.DTOs;

namespace SistemaReclamos.Services;

public interface IExcelImportService
{
    Task<ImportExcelResultadoDto> ImportarHistoricoAsync(IFormFile archivo, CancellationToken cancellationToken = default);
    Task<ImportExcelResultadoDto> ImportarHistoricosAsync(IEnumerable<IFormFile> archivos, CancellationToken cancellationToken = default);
    Task<Anexo3AnalisisResultadoDto> AnalizarAnexo3Async(IFormFile archivo, CancellationToken cancellationToken = default);
}
