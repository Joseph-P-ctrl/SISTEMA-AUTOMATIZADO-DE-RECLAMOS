using System.ComponentModel.DataAnnotations;

namespace SistemaReclamos.Models;

public class EvaluacionReclamo
{
    public int Id { get; set; }

    public int ReclamoId { get; set; }

    public Reclamo Reclamo { get; set; } = default!;

    public DateTime FechaEvaluacion { get; set; } = DateTime.UtcNow;

    public decimal PromedioUltimos12Periodos { get; set; }

    public decimal ConsumoPeriodoReclamado { get; set; }

    public decimal VariacionPorcentual { get; set; }

    public bool SuperaCuarentaPorciento { get; set; }

    public bool TieneLecturasCero { get; set; }

    public bool ErrorDetectado { get; set; }

    public bool RequiereContraste { get; set; }

    public decimal PromedioCalculado { get; set; }

    [MaxLength(30)]
    public string ReglaVersion { get; set; } = "v1";

    public ResultadoEvaluacion Resultado { get; set; }

    [MaxLength(500)]
    public string Observaciones { get; set; } = string.Empty;
}
