using SistemaReclamos.Models;

namespace SistemaReclamos.RulesEngine;

public class ReglaEvaluacionResultado
{
    public decimal PromedioUltimos12Periodos { get; set; }
    public decimal PromedioCalculado { get; set; }
    public decimal ConsumoPeriodoReclamado { get; set; }
    public decimal VariacionPorcentual { get; set; }
    public bool SuperaCuarentaPorciento { get; set; }
    public bool TieneLecturasCero { get; set; }
    public bool ErrorDetectado { get; set; }
    public bool RequiereContraste { get; set; }
    public decimal MontoRefacturadoSugerido { get; set; }
    public string ReglaVersion { get; set; } = "v2";
    public ResultadoEvaluacion Resultado { get; set; }
    public string Observaciones { get; set; } = string.Empty;
}
