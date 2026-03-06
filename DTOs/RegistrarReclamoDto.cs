using System.ComponentModel.DataAnnotations;
using SistemaReclamos.Models;

namespace SistemaReclamos.DTOs;

public class RegistrarReclamoDto
{
    [Required]
    [MaxLength(30)]
    public string NumeroSuministro { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string ClienteNombre { get; set; } = string.Empty;

    [Required]
    public DateTime PeriodoReclamado { get; set; }

    public TipoReclamo TipoReclamo { get; set; } = TipoReclamo.ExcesoConsumo;

    [Range(0, double.MaxValue)]
    public decimal ConsumoPeriodoReclamado { get; set; }

    [MaxLength(300)]
    public string? Motivo { get; set; }

    [MaxLength(100)]
    public string? Resolutor { get; set; }
}
