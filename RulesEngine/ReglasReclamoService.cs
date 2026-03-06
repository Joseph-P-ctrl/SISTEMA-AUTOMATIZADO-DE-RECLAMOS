using SistemaReclamos.Models;

namespace SistemaReclamos.RulesEngine;

public class ReglasReclamoService : IReglasReclamoService
{
    private const decimal TarifaRefacturacion = 0.85m;

    public ReglaEvaluacionResultado Evaluar(Reclamo reclamo, IReadOnlyCollection<HistoricoConsumo> historico)
    {
        if (reclamo.TipoReclamo == TipoReclamo.AlumbradoPublico)
        {
            return new ReglaEvaluacionResultado
            {
                ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
                Resultado = ResultadoEvaluacion.Improcedente,
                Observaciones = "El caso corresponde a materia no reclamable en esta vía (alumbrado público)."
            };
        }

        if (reclamo.TipoReclamo == TipoReclamo.Denuncia)
        {
            return new ReglaEvaluacionResultado
            {
                ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
                Resultado = ResultadoEvaluacion.Inadmisible,
                Observaciones = "El caso corresponde a denuncia y no a reclamo de facturación."
            };
        }

        if (reclamo.TipoReclamo != TipoReclamo.ExcesoConsumo)
        {
            return new ReglaEvaluacionResultado
            {
                ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
                Resultado = ResultadoEvaluacion.NoCumpleCriterios,
                Observaciones = "Tipo de reclamo no automatizable con el motor técnico de exceso de consumo."
            };
        }

        if (historico.Count < 12)
        {
            return new ReglaEvaluacionResultado
            {
                ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
                Resultado = ResultadoEvaluacion.NoCumpleCriterios,
                Observaciones = "No existen 12 periodos históricos para una evaluación confiable."
            };
        }

        var historicoOrdenado = historico
            .Where(x => x.Periodo < reclamo.PeriodoReclamado)
            .OrderByDescending(x => x.Periodo)
            .Take(12)
            .ToList();

        if (historicoOrdenado.Count < 12)
        {
            return new ReglaEvaluacionResultado
            {
                ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
                Resultado = ResultadoEvaluacion.NoCumpleCriterios,
                Observaciones = "No existen 12 periodos previos al periodo reclamado."
            };
        }

        var promedio = historicoOrdenado.Average(x => x.ConsumoKwh);
        var tieneLecturasCero = historicoOrdenado.Any(x =>
            x.ConsumoKwh <= 0 ||
            x.LecturaInicial <= 0 ||
            x.LecturaFinal <= 0);

        var requiereContraste = historicoOrdenado.Any(x =>
            x.CambioMedidor ||
            string.Equals(x.MedidorTipo, "Poste", StringComparison.OrdinalIgnoreCase));

        var errorDetectado = tieneLecturasCero || requiereContraste;

        if (promedio <= 0 || tieneLecturasCero)
        {
            return new ReglaEvaluacionResultado
            {
                PromedioUltimos12Periodos = promedio,
                PromedioCalculado = promedio,
                ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
                TieneLecturasCero = tieneLecturasCero,
                ErrorDetectado = true,
                RequiereContraste = requiereContraste,
                Resultado = ResultadoEvaluacion.NoCumpleCriterios,
                Observaciones = "Se detectaron lecturas en cero o promedio inválido en el histórico."
            };
        }

        var variacion = ((reclamo.ConsumoPeriodoReclamado - promedio) / promedio) * 100;
        var superaCuarenta = variacion > 40;
        var excesoConsumo = Math.Max(reclamo.ConsumoPeriodoReclamado - promedio, 0);
        var montoRefacturado = Math.Round(excesoConsumo * TarifaRefacturacion, 2, MidpointRounding.AwayFromZero);

        var resultado = superaCuarenta
            ? (requiereContraste ? ResultadoEvaluacion.Excede40 : ResultadoEvaluacion.Fundado)
            : ResultadoEvaluacion.Infundado;

        var observacion = resultado switch
        {
            ResultadoEvaluacion.Fundado => "Se detectó incremento mayor al 40% y corresponde evaluación favorable del reclamo.",
            ResultadoEvaluacion.Excede40 => "Se detectó incremento mayor al 40%, pero requiere contraste técnico por tipo/cambio de medidor.",
            _ => "No se detecta incremento mayor al 40% respecto al promedio de los últimos 12 periodos."
        };

        return new ReglaEvaluacionResultado
        {
            PromedioUltimos12Periodos = promedio,
            PromedioCalculado = promedio,
            ConsumoPeriodoReclamado = reclamo.ConsumoPeriodoReclamado,
            VariacionPorcentual = variacion,
            SuperaCuarentaPorciento = superaCuarenta,
            TieneLecturasCero = tieneLecturasCero,
            ErrorDetectado = errorDetectado,
            RequiereContraste = requiereContraste,
            MontoRefacturadoSugerido = montoRefacturado,
            ReglaVersion = "v2",
            Resultado = resultado,
            Observaciones = observacion
        };
    }
}
