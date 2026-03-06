using System.ComponentModel.DataAnnotations;

namespace SistemaReclamos.Models;

public class HistoricoConsumo
{
    public int Id { get; set; }

    [Required]
    [MaxLength(30)]
    public string NumeroSuministro { get; set; } = string.Empty;

    public DateTime Periodo { get; set; }

    public decimal Lectura { get; set; }

    public decimal ConsumoKwh { get; set; }

    public decimal LecturaInicial { get; set; }

    public decimal LecturaFinal { get; set; }

    [MaxLength(30)]
    public string TipoLectura { get; set; } = "Real";

    [MaxLength(30)]
    public string MedidorTipo { get; set; } = "Interior";

    public bool CambioMedidor { get; set; }
}
