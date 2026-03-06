namespace SistemaReclamos.DTOs;

public class MetricasReclamosDto
{
    public int TotalReclamos { get; set; }
    public int TotalFundados { get; set; }
    public int TotalInfundados { get; set; }
    public int TotalNoCumpleCriterios { get; set; }
    public int TotalImprocedentes { get; set; }
    public int TotalInadmisibles { get; set; }
    public int TotalExcede40 { get; set; }
    public decimal PromedioVariacionPorcentual { get; set; }
    public decimal MontoTotalRefacturado { get; set; }
}
