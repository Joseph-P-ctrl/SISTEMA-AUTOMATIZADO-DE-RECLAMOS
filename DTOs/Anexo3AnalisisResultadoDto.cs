namespace SistemaReclamos.DTOs;

public class Anexo3AnalisisResultadoDto
{
    public string NombreArchivoOriginal { get; set; } = string.Empty;
    public string NombreArchivoCopia { get; set; } = string.Empty;
    public string RutaCopia { get; set; } = string.Empty;
    public string HojaProcesada { get; set; } = string.Empty;
    public List<string> ColumnasDetectadas { get; set; } = new();
    public CamposObjetivoAnexo3Dto CamposObjetivo { get; set; } = new();
    public int FilasAnalizadas { get; set; }
    public int FilasVaciasEliminadas { get; set; }
    public int FilasTotalesEliminadas { get; set; }
    public int FilasConsumoNoNumerico { get; set; }
    public int SuministrosUnicos { get; set; }
    public int SuministrosCon12Meses { get; set; }
    public int PeriodosUnicos { get; set; }
    public bool TraeDoceMesesPorSuministro { get; set; }
    public bool SoloMesReclamado { get; set; }
    public string GranularidadInferida { get; set; } = "Indeterminada";
    public Dictionary<string, int> ClasificacionResumen { get; set; } = new();
    public List<string> Advertencias { get; set; } = new();
}

public class CamposObjetivoAnexo3Dto
{
    public bool NumeroSuministro { get; set; }
    public bool PeriodoFacturacion { get; set; }
    public bool ConsumoKwh { get; set; }
    public bool FechaLectura { get; set; }
    public bool TipoLectura { get; set; }
    public bool EstadoReclamo { get; set; }
    public bool MontoFacturado { get; set; }
    public bool CodigoMedidor { get; set; }
}