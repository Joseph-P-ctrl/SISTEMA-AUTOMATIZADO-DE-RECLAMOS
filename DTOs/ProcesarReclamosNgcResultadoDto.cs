namespace SistemaReclamos.DTOs;

public class ProcesarReclamosNgcResultadoDto
{
    public string NombreArchivoEntrada { get; set; } = string.Empty;
    public int TotalFilasLeidas { get; set; }
    public int TotalProcesadas { get; set; }
    public int TotalExcedentes { get; set; }
    public int TotalNoExcedentes { get; set; }
    public int TotalErrores { get; set; }
    public string? ArchivoNgcNombre { get; set; }
    public string? ArchivoNgcRuta { get; set; }
    public List<string> Errores { get; set; } = new();
    public List<CasoProcesadoNgcDto> Casos { get; set; } = new();
}

public class CasoProcesadoNgcDto
{
    public int FilaExcel { get; set; }
    public int? ReclamoId { get; set; }
    public string NumeroSuministro { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
    public string Clasificacion { get; set; } = "NO EXCEDENTE";
    public decimal ConsumoActualKwh { get; set; }
    public decimal PromedioHistoricoKwh { get; set; }
    public decimal VariacionPorcentual { get; set; }
    public int CasosSimilaresPrevios { get; set; }
    public bool RequiereContraste { get; set; }
    public DateTime? FechaHoraContraste { get; set; }
    public string? TipoTrabajo { get; set; }
    public string? CartaRuta { get; set; }
    public string Observacion { get; set; } = string.Empty;
}
