using System.ComponentModel.DataAnnotations;

namespace SistemaReclamos.Models;

public class Reclamo
{
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    public string NumeroSuministro { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string ClienteNombre { get; set; } = string.Empty;

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public DateTime PeriodoReclamado { get; set; }

    public TipoReclamo TipoReclamo { get; set; } = TipoReclamo.ExcesoConsumo;

    public EstadoReclamo Estado { get; set; } = EstadoReclamo.Registrado;

    public decimal ConsumoPeriodoReclamado { get; set; }

    [MaxLength(300)]
    public string? Motivo { get; set; }

    [MaxLength(100)]
    public string? Resolutor { get; set; }

    public ResultadoEvaluacion? ClasificacionAutomatica { get; set; }

    public ResultadoEvaluacion? ResultadoFinal { get; set; }

    public decimal MontoRefacturado { get; set; }

    public EvaluacionReclamo? Evaluacion { get; set; }

    public ICollection<OrdenTrabajo> OrdenesTrabajo { get; set; } = new List<OrdenTrabajo>();
}
