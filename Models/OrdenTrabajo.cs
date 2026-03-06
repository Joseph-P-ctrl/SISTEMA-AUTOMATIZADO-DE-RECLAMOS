using System.ComponentModel.DataAnnotations;

namespace SistemaReclamos.Models;

public class OrdenTrabajo
{
    public int Id { get; set; }

    public int ReclamoId { get; set; }

    public Reclamo Reclamo { get; set; } = default!;

    [Required]
    [MaxLength(30)]
    public string NumeroOrden { get; set; } = string.Empty;

    public DateTime FechaGeneracion { get; set; } = DateTime.UtcNow;

    public DateTime? FechaVisita { get; set; }

    public decimal? LecturaTomada { get; set; }

    public bool ActaGenerada { get; set; }

    [MaxLength(100)]
    public string TipoTrabajo { get; set; } = "Inspección";

    [MaxLength(50)]
    public string Estado { get; set; } = "Pendiente";
}
