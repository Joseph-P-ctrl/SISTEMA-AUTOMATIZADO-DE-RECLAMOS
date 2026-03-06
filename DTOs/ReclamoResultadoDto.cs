using SistemaReclamos.Models;

namespace SistemaReclamos.DTOs;

public class ReclamoResultadoDto
{
    public int ReclamoId { get; set; }
    public string NumeroSuministro { get; set; } = string.Empty;
    public string ClienteNombre { get; set; } = string.Empty;
    public TipoReclamo TipoReclamo { get; set; }
    public EstadoReclamo Estado { get; set; }
    public string? Resolutor { get; set; }
    public ResultadoEvaluacion? ClasificacionAutomatica { get; set; }
    public ResultadoEvaluacion? ResultadoFinal { get; set; }
    public decimal MontoRefacturado { get; set; }
    public EvaluacionResultadoDto? Evaluacion { get; set; }
    public string? PdfBase64 { get; set; }
}
