using Microsoft.AspNetCore.Mvc;
using SistemaReclamos.DTOs;
using SistemaReclamos.Services;

namespace SistemaReclamos.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReclamosController : ControllerBase
{
    private readonly IExcelImportService _excelImportService;
    private readonly IProcesamientoReclamoService _procesamientoReclamoService;
    private readonly IFlujoNgcService _flujoNgcService;

    public ReclamosController(
        IExcelImportService excelImportService,
        IProcesamientoReclamoService procesamientoReclamoService,
        IFlujoNgcService flujoNgcService)
    {
        _excelImportService = excelImportService;
        _procesamientoReclamoService = procesamientoReclamoService;
        _flujoNgcService = flujoNgcService;
    }

    [HttpPost("procesar-ngc")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ProcesarReclamosNgcResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcesarNgc([FromForm] CargarExcelRequestDto request, CancellationToken cancellationToken)
    {
        var archivo = request.ObtenerArchivos().FirstOrDefault();
        if (archivo is null)
        {
            return BadRequest(new { mensaje = "Debe seleccionar un archivo Excel de reclamos." });
        }

        try
        {
            var resultado = await _flujoNgcService.ProcesarExcelReclamosAsync(archivo, cancellationToken);
            return Ok(resultado);
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("ngc/login-extraccion")]
    [ProducesResponseType(typeof(NgcExtraccionResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LoginExtraccionNgc([FromBody] NgcLoginRequestDto request, [FromServices] INgcDataExtractionService ngcService, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await ngcService.ExtraerLeidosYNoLeidosAsync(request, cancellationToken);
            return Ok(resultado);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("descargas/ngc/{nombreArchivo}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult DescargarArchivoNgc([FromRoute] string nombreArchivo)
    {
        if (string.IsNullOrWhiteSpace(nombreArchivo) || nombreArchivo.Contains("..") || nombreArchivo.Contains('/') || nombreArchivo.Contains('\\'))
        {
            return NotFound();
        }

        var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "Samples", "NGC");
        var ruta = Path.Combine(carpeta, nombreArchivo);
        if (!System.IO.File.Exists(ruta))
        {
            return NotFound();
        }

        var contenido = System.IO.File.ReadAllBytes(ruta);
        return File(contenido, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
    }

    [HttpPost("cargar-excel")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ImportExcelResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CargarExcel([FromForm] CargarExcelRequestDto request, CancellationToken cancellationToken)
    {
        var archivos = request.ObtenerArchivos();
        if (archivos.Count == 0)
        {
            return BadRequest(new { mensaje = "Debe seleccionar al menos un archivo Excel." });
        }

        try
        {
            var resultado = await _excelImportService.ImportarHistoricosAsync(archivos, cancellationToken);
            return Ok(resultado);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("analizar-anexo3")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(Anexo3AnalisisResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AnalizarAnexo3([FromForm] CargarExcelRequestDto request, CancellationToken cancellationToken)
    {
        var archivo = request.ObtenerArchivos().FirstOrDefault();
        if (archivo is null)
        {
            return BadRequest(new { mensaje = "Debe seleccionar un archivo Excel para analizar." });
        }

        try
        {
            var resultado = await _excelImportService.AnalizarAnexo3Async(archivo, cancellationToken);
            return Ok(resultado);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPost("registrar")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegistrarReclamo([FromBody] RegistrarReclamoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var reclamo = await _procesamientoReclamoService.RegistrarReclamoAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(ConsultarResultado), new { id = reclamo.Id }, new { reclamo.Id });
    }

    [HttpPost("{id:int}/evaluar")]
    [ProducesResponseType(typeof(EvaluacionResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EvaluarAutomaticamente([FromRoute] int id, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _procesamientoReclamoService.EvaluarReclamoAutomaticamenteAsync(id, cancellationToken);
            return Ok(resultado);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    [HttpGet("{id:int}/resultado")]
    [ProducesResponseType(typeof(ReclamoResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConsultarResultado([FromRoute] int id, [FromQuery] bool incluirPdf, CancellationToken cancellationToken)
    {
        var resultado = await _procesamientoReclamoService.ObtenerResultadoAsync(id, incluirPdf, cancellationToken);
        if (resultado is null)
        {
            return NotFound();
        }

        return Ok(resultado);
    }

    [HttpGet("{id:int}/resultado-excel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarResultadoExcel([FromRoute] int id, CancellationToken cancellationToken)
    {
        var contenido = await _procesamientoReclamoService.GenerarResultadoExcelAsync(id, cancellationToken);
        if (contenido is null)
        {
            return NotFound();
        }

        var nombreArchivo = $"resultado-reclamo-{id}-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
        return File(
            contenido,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            nombreArchivo);
    }

    [HttpGet("metricas")]
    [ProducesResponseType(typeof(MetricasReclamosDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerMetricas(CancellationToken cancellationToken)
    {
        var resultado = await _procesamientoReclamoService.ObtenerMetricasAsync(cancellationToken);
        return Ok(resultado);
    }

    [HttpGet("metricas-excel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> DescargarMetricasExcel(CancellationToken cancellationToken)
    {
        var contenido = await _procesamientoReclamoService.GenerarMetricasExcelAsync(cancellationToken);
        var nombreArchivo = $"metricas-reclamos-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";

        return File(
            contenido,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            nombreArchivo);
    }
}
