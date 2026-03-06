using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using SistemaReclamos.Data;
using SistemaReclamos.DTOs;
using SistemaReclamos.Models;
using SistemaReclamos.RulesEngine;

namespace SistemaReclamos.Services;

public class ProcesamientoReclamoService : IProcesamientoReclamoService
{
    private readonly ReclamosDbContext _dbContext;
    private readonly IReglasReclamoService _reglasReclamoService;
    private readonly IPdfResolucionService _pdfResolucionService;

    public ProcesamientoReclamoService(
        ReclamosDbContext dbContext,
        IReglasReclamoService reglasReclamoService,
        IPdfResolucionService pdfResolucionService)
    {
        _dbContext = dbContext;
        _reglasReclamoService = reglasReclamoService;
        _pdfResolucionService = pdfResolucionService;
    }

    public async Task<Reclamo> RegistrarReclamoAsync(RegistrarReclamoDto dto, CancellationToken cancellationToken = default)
    {
        var numeroSuministro = dto.NumeroSuministro.Trim();
        var clienteNombre = dto.ClienteNombre.Trim();
        var motivo = dto.Motivo?.Trim();
        var resolutor = dto.Resolutor?.Trim();
        var periodo = dto.PeriodoReclamado.Date;

        var reclamoExistente = await _dbContext.Reclamos
            .FirstOrDefaultAsync(x =>
                x.NumeroSuministro == numeroSuministro &&
                x.TipoReclamo == dto.TipoReclamo &&
                x.PeriodoReclamado.Date == periodo,
                cancellationToken);

        if (reclamoExistente is not null)
        {
            reclamoExistente.ClienteNombre = clienteNombre;
            reclamoExistente.ConsumoPeriodoReclamado = dto.ConsumoPeriodoReclamado;
            reclamoExistente.Motivo = motivo;
            reclamoExistente.Resolutor = resolutor;
            reclamoExistente.Estado = EstadoReclamo.Registrado;
            reclamoExistente.ClasificacionAutomatica = null;
            reclamoExistente.ResultadoFinal = null;
            reclamoExistente.MontoRefacturado = 0;

            await _dbContext.SaveChangesAsync(cancellationToken);
            return reclamoExistente;
        }

        var reclamo = new Reclamo
        {
            NumeroSuministro = numeroSuministro,
            ClienteNombre = clienteNombre,
            PeriodoReclamado = periodo,
            TipoReclamo = dto.TipoReclamo,
            Estado = EstadoReclamo.Registrado,
            ConsumoPeriodoReclamado = dto.ConsumoPeriodoReclamado,
            Motivo = motivo,
            Resolutor = resolutor
        };

        _dbContext.Reclamos.Add(reclamo);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return reclamo;
    }

    public async Task<EvaluacionResultadoDto> EvaluarReclamoAutomaticamenteAsync(int reclamoId, CancellationToken cancellationToken = default)
    {
        var reclamo = await _dbContext.Reclamos
            .FirstOrDefaultAsync(x => x.Id == reclamoId, cancellationToken)
            ?? throw new KeyNotFoundException($"No existe el reclamo con id {reclamoId}.");

        reclamo.Estado = EstadoReclamo.EnEvaluacion;

        var historico = await _dbContext.HistoricosConsumo
            .Where(x => x.NumeroSuministro == reclamo.NumeroSuministro)
            .OrderByDescending(x => x.Periodo)
            .Take(24)
            .ToListAsync(cancellationToken);

        var resultadoReglas = _reglasReclamoService.Evaluar(reclamo, historico);

        var evaluacionExistente = await _dbContext.EvaluacionesReclamo
            .FirstOrDefaultAsync(x => x.ReclamoId == reclamoId, cancellationToken);

        if (evaluacionExistente is null)
        {
            evaluacionExistente = new EvaluacionReclamo { ReclamoId = reclamoId };
            _dbContext.EvaluacionesReclamo.Add(evaluacionExistente);
        }

        evaluacionExistente.PromedioUltimos12Periodos = resultadoReglas.PromedioUltimos12Periodos;
        evaluacionExistente.PromedioCalculado = resultadoReglas.PromedioCalculado;
        evaluacionExistente.ConsumoPeriodoReclamado = resultadoReglas.ConsumoPeriodoReclamado;
        evaluacionExistente.VariacionPorcentual = resultadoReglas.VariacionPorcentual;
        evaluacionExistente.SuperaCuarentaPorciento = resultadoReglas.SuperaCuarentaPorciento;
        evaluacionExistente.TieneLecturasCero = resultadoReglas.TieneLecturasCero;
        evaluacionExistente.ErrorDetectado = resultadoReglas.ErrorDetectado;
        evaluacionExistente.RequiereContraste = resultadoReglas.RequiereContraste;
        evaluacionExistente.ReglaVersion = resultadoReglas.ReglaVersion;
        evaluacionExistente.Resultado = resultadoReglas.Resultado;
        evaluacionExistente.Observaciones = resultadoReglas.Observaciones;
        evaluacionExistente.FechaEvaluacion = DateTime.UtcNow;

        reclamo.ClasificacionAutomatica = resultadoReglas.Resultado;
        reclamo.ResultadoFinal = resultadoReglas.Resultado;
        reclamo.MontoRefacturado = resultadoReglas.Resultado is ResultadoEvaluacion.Fundado or ResultadoEvaluacion.Excede40
            ? resultadoReglas.MontoRefacturadoSugerido
            : 0;
        reclamo.Estado = EstadoReclamo.Resuelto;

        if (resultadoReglas.RequiereContraste)
        {
            var ordenPendiente = await _dbContext.OrdenesTrabajo
                .AnyAsync(x => x.ReclamoId == reclamoId && x.Estado == "Pendiente", cancellationToken);

            if (!ordenPendiente)
            {
                _dbContext.OrdenesTrabajo.Add(new OrdenTrabajo
                {
                    ReclamoId = reclamoId,
                    NumeroOrden = $"OT-{DateTime.UtcNow:yyyyMMddHHmmss}-{reclamoId}",
                    TipoTrabajo = "Contraste de lectura",
                    Estado = "Pendiente",
                    FechaVisita = DateTime.UtcNow.AddDays(2)
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new EvaluacionResultadoDto
        {
            ReclamoId = reclamoId,
            PromedioUltimos12Periodos = evaluacionExistente.PromedioUltimos12Periodos,
            PromedioCalculado = evaluacionExistente.PromedioCalculado,
            ConsumoPeriodoReclamado = evaluacionExistente.ConsumoPeriodoReclamado,
            VariacionPorcentual = evaluacionExistente.VariacionPorcentual,
            SuperaCuarentaPorciento = evaluacionExistente.SuperaCuarentaPorciento,
            TieneLecturasCero = evaluacionExistente.TieneLecturasCero,
            ErrorDetectado = evaluacionExistente.ErrorDetectado,
            RequiereContraste = evaluacionExistente.RequiereContraste,
            MontoRefacturadoSugerido = reclamo.MontoRefacturado,
            Resultado = evaluacionExistente.Resultado,
            Observaciones = evaluacionExistente.Observaciones
        };
    }

    public async Task<ReclamoResultadoDto?> ObtenerResultadoAsync(int reclamoId, bool incluirPdf = false, CancellationToken cancellationToken = default)
    {
        var reclamo = await _dbContext.Reclamos
            .Include(x => x.Evaluacion)
            .FirstOrDefaultAsync(x => x.Id == reclamoId, cancellationToken);

        if (reclamo is null)
        {
            return null;
        }

        var resultado = new ReclamoResultadoDto
        {
            ReclamoId = reclamo.Id,
            NumeroSuministro = reclamo.NumeroSuministro,
            ClienteNombre = reclamo.ClienteNombre,
            TipoReclamo = reclamo.TipoReclamo,
            Estado = reclamo.Estado,
            Resolutor = reclamo.Resolutor,
            ClasificacionAutomatica = reclamo.ClasificacionAutomatica,
            ResultadoFinal = reclamo.ResultadoFinal,
            MontoRefacturado = reclamo.MontoRefacturado,
            Evaluacion = reclamo.Evaluacion is null
                ? null
                : new EvaluacionResultadoDto
                {
                    ReclamoId = reclamo.Id,
                    PromedioUltimos12Periodos = reclamo.Evaluacion.PromedioUltimos12Periodos,
                    PromedioCalculado = reclamo.Evaluacion.PromedioCalculado,
                    ConsumoPeriodoReclamado = reclamo.Evaluacion.ConsumoPeriodoReclamado,
                    VariacionPorcentual = reclamo.Evaluacion.VariacionPorcentual,
                    SuperaCuarentaPorciento = reclamo.Evaluacion.SuperaCuarentaPorciento,
                    TieneLecturasCero = reclamo.Evaluacion.TieneLecturasCero,
                    ErrorDetectado = reclamo.Evaluacion.ErrorDetectado,
                    RequiereContraste = reclamo.Evaluacion.RequiereContraste,
                    MontoRefacturadoSugerido = reclamo.MontoRefacturado,
                    Resultado = reclamo.Evaluacion.Resultado,
                    Observaciones = reclamo.Evaluacion.Observaciones
                }
        };

        if (incluirPdf && reclamo.Evaluacion is not null)
        {
            var pdfBytes = await _pdfResolucionService.GenerarResolucionAsync(reclamo, reclamo.Evaluacion, cancellationToken);
            resultado.PdfBase64 = Convert.ToBase64String(pdfBytes);
        }

        return resultado;
    }

    public async Task<byte[]?> GenerarResultadoExcelAsync(int reclamoId, CancellationToken cancellationToken = default)
    {
        var resultado = await ObtenerResultadoAsync(reclamoId, incluirPdf: false, cancellationToken);
        if (resultado is null)
        {
            return null;
        }

        using var workbook = new XLWorkbook();
        var resumen = workbook.Worksheets.Add("Resumen");

        resumen.Cell("A1").Value = "Campo";
        resumen.Cell("B1").Value = "Valor";
        resumen.Range("A1:B1").Style.Font.Bold = true;

        var row = 2;
        resumen.Cell(row, 1).Value = "ReclamoId";
        resumen.Cell(row++, 2).Value = resultado.ReclamoId;
        resumen.Cell(row, 1).Value = "NumeroSuministro";
        resumen.Cell(row++, 2).Value = resultado.NumeroSuministro;
        resumen.Cell(row, 1).Value = "ClienteNombre";
        resumen.Cell(row++, 2).Value = resultado.ClienteNombre;
        resumen.Cell(row, 1).Value = "TipoReclamo";
        resumen.Cell(row++, 2).Value = resultado.TipoReclamo.ToString();
        resumen.Cell(row, 1).Value = "Estado";
        resumen.Cell(row++, 2).Value = resultado.Estado.ToString();
        resumen.Cell(row, 1).Value = "Resolutor";
        resumen.Cell(row++, 2).Value = resultado.Resolutor ?? string.Empty;
        resumen.Cell(row, 1).Value = "ClasificacionAutomatica";
        resumen.Cell(row++, 2).Value = resultado.ClasificacionAutomatica?.ToString() ?? string.Empty;
        resumen.Cell(row, 1).Value = "ResultadoFinal";
        resumen.Cell(row++, 2).Value = resultado.ResultadoFinal?.ToString() ?? string.Empty;
        resumen.Cell(row, 1).Value = "MontoRefacturado";
        resumen.Cell(row++, 2).Value = resultado.MontoRefacturado;

        if (resultado.Evaluacion is not null)
        {
            var eval = workbook.Worksheets.Add("Evaluacion");
            eval.Cell("A1").Value = "Campo";
            eval.Cell("B1").Value = "Valor";
            eval.Range("A1:B1").Style.Font.Bold = true;

            var evalRow = 2;
            eval.Cell(evalRow, 1).Value = "PromedioUltimos12Periodos";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.PromedioUltimos12Periodos;
            eval.Cell(evalRow, 1).Value = "PromedioCalculado";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.PromedioCalculado;
            eval.Cell(evalRow, 1).Value = "ConsumoPeriodoReclamado";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.ConsumoPeriodoReclamado;
            eval.Cell(evalRow, 1).Value = "VariacionPorcentual";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.VariacionPorcentual;
            eval.Cell(evalRow, 1).Value = "SuperaCuarentaPorciento";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.SuperaCuarentaPorciento;
            eval.Cell(evalRow, 1).Value = "TieneLecturasCero";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.TieneLecturasCero;
            eval.Cell(evalRow, 1).Value = "ErrorDetectado";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.ErrorDetectado;
            eval.Cell(evalRow, 1).Value = "RequiereContraste";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.RequiereContraste;
            eval.Cell(evalRow, 1).Value = "MontoRefacturadoSugerido";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.MontoRefacturadoSugerido;
            eval.Cell(evalRow, 1).Value = "Resultado";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.Resultado.ToString();
            eval.Cell(evalRow, 1).Value = "Observaciones";
            eval.Cell(evalRow++, 2).Value = resultado.Evaluacion.Observaciones ?? string.Empty;

            eval.Columns().AdjustToContents();
        }

        resumen.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> GenerarMetricasExcelAsync(CancellationToken cancellationToken = default)
    {
        var metricas = await ObtenerMetricasAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var resumen = workbook.Worksheets.Add("Metricas");

        resumen.Cell("A1").Value = "Resumen General de Reclamos";
        resumen.Range("A1:D1").Merge().Style.Font.Bold = true;
        resumen.Range("A1:D1").Style.Font.FontSize = 14;

        resumen.Cell("A3").Value = "Métrica";
        resumen.Cell("B3").Value = "Valor";
        resumen.Range("A3:B3").Style.Font.Bold = true;

        var row = 4;
        resumen.Cell(row, 1).Value = "Total Reclamos";
        resumen.Cell(row++, 2).Value = metricas.TotalReclamos;
        resumen.Cell(row, 1).Value = "Monto Total Refacturado";
        resumen.Cell(row, 2).Value = metricas.MontoTotalRefacturado;
        resumen.Cell(row++, 2).Style.NumberFormat.Format = "#,##0.00";
        resumen.Cell(row, 1).Value = "Promedio Variación (%)";
        resumen.Cell(row, 2).Value = metricas.PromedioVariacionPorcentual;
        resumen.Cell(row++, 2).Style.NumberFormat.Format = "0.00";

        var distribucionStartRow = 9;
        resumen.Cell(distribucionStartRow, 1).Value = "Distribución por Resultado";
        resumen.Range(distribucionStartRow, 1, distribucionStartRow, 4).Merge().Style.Font.Bold = true;

        resumen.Cell(distribucionStartRow + 1, 1).Value = "Resultado";
        resumen.Cell(distribucionStartRow + 1, 2).Value = "Total";
        resumen.Cell(distribucionStartRow + 1, 3).Value = "Participación";
        resumen.Cell(distribucionStartRow + 1, 4).Value = "Barras";
        resumen.Range(distribucionStartRow + 1, 1, distribucionStartRow + 1, 4).Style.Font.Bold = true;

        var items = new[]
        {
            new { Resultado = "Fundado", Total = metricas.TotalFundados },
            new { Resultado = "Infundado", Total = metricas.TotalInfundados },
            new { Resultado = "No Cumple Criterios", Total = metricas.TotalNoCumpleCriterios },
            new { Resultado = "Improcedente", Total = metricas.TotalImprocedentes },
            new { Resultado = "Inadmisible", Total = metricas.TotalInadmisibles },
            new { Resultado = "Excede 40%", Total = metricas.TotalExcede40 }
        };

        var maxTotal = Math.Max(1, items.Max(x => x.Total));
        var dataStart = distribucionStartRow + 2;

        for (var i = 0; i < items.Length; i++)
        {
            var currentRow = dataStart + i;
            var item = items[i];
            var participacion = metricas.TotalReclamos == 0
                ? 0m
                : (decimal)item.Total / metricas.TotalReclamos;
            var longitudBarra = (int)Math.Round((decimal)item.Total / maxTotal * 30, MidpointRounding.AwayFromZero);

            resumen.Cell(currentRow, 1).Value = item.Resultado;
            resumen.Cell(currentRow, 2).Value = item.Total;
            resumen.Cell(currentRow, 3).Value = participacion;
            resumen.Cell(currentRow, 3).Style.NumberFormat.Format = "0.00%";
            resumen.Cell(currentRow, 4).Value = new string('█', Math.Max(0, longitudBarra));
        }

        resumen.Range(dataStart, 4, dataStart + items.Length - 1, 4).Style.Font.FontName = "Consolas";

        var lastDataRow = dataStart + items.Length - 1;
        resumen.Range(distribucionStartRow + 1, 1, lastDataRow, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        resumen.Range(distribucionStartRow + 1, 1, lastDataRow, 4).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        resumen.Columns("A:D").AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<MetricasReclamosDto> ObtenerMetricasAsync(CancellationToken cancellationToken = default)
    {
        var totalReclamos = await _dbContext.Reclamos.CountAsync(cancellationToken);
        var evaluaciones = _dbContext.EvaluacionesReclamo.AsQueryable();

        var totalFundados = await evaluaciones.CountAsync(x => x.Resultado == ResultadoEvaluacion.Fundado, cancellationToken);
        var totalInfundados = await evaluaciones.CountAsync(x => x.Resultado == ResultadoEvaluacion.Infundado, cancellationToken);
        var totalNoCumple = await evaluaciones.CountAsync(x => x.Resultado == ResultadoEvaluacion.NoCumpleCriterios, cancellationToken);
        var totalImprocedentes = await evaluaciones.CountAsync(x => x.Resultado == ResultadoEvaluacion.Improcedente, cancellationToken);
        var totalInadmisibles = await evaluaciones.CountAsync(x => x.Resultado == ResultadoEvaluacion.Inadmisible, cancellationToken);
        var totalExcede40 = await evaluaciones.CountAsync(x => x.Resultado == ResultadoEvaluacion.Excede40, cancellationToken);
        var promedioVariacion = await evaluaciones
            .Where(x => x.Resultado == ResultadoEvaluacion.Fundado || x.Resultado == ResultadoEvaluacion.Excede40 || x.Resultado == ResultadoEvaluacion.Infundado)
            .Select(x => (decimal?)x.VariacionPorcentual)
            .AverageAsync(cancellationToken) ?? 0;

        var montoTotalRefacturado = await _dbContext.Reclamos.SumAsync(x => x.MontoRefacturado, cancellationToken);

        return new MetricasReclamosDto
        {
            TotalReclamos = totalReclamos,
            TotalFundados = totalFundados,
            TotalInfundados = totalInfundados,
            TotalNoCumpleCriterios = totalNoCumple,
            TotalImprocedentes = totalImprocedentes,
            TotalInadmisibles = totalInadmisibles,
            TotalExcede40 = totalExcede40,
            PromedioVariacionPorcentual = Math.Round(promedioVariacion, 2),
            MontoTotalRefacturado = Math.Round(montoTotalRefacturado, 2)
        };
    }
}
