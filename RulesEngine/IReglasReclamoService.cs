using SistemaReclamos.Models;

namespace SistemaReclamos.RulesEngine;

public interface IReglasReclamoService
{
    ReglaEvaluacionResultado Evaluar(Reclamo reclamo, IReadOnlyCollection<HistoricoConsumo> historico);
}
