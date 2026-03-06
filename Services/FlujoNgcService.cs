using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaReclamos.Data;
using SistemaReclamos.DTOs;
using SistemaReclamos.Models;
using System.Globalization;

namespace SistemaReclamos.Services;

public class FlujoNgcService : IFlujoNgcService
{
    private readonly ReclamosDbContext _dbContext;
    private readonly IPdfResolucionService _pdfResolucionService;

    private static readonly string[] Tecnicos = ["TEC-01", "TEC-02", "TEC-03"];
    private static readonly TimeSpan[] Slots =
    [
        new TimeSpan(9, 0, 0),
        new TimeSpan(11, 0, 0),
        new TimeSpan(14, 0, 0),
        new TimeSpan(16, 0, 0)
    ];

    private const int MaxContrastesPorDia = 6;

    public FlujoNgcService(
        ReclamosDbContext dbContext,
        IPdfResolucionService pdfResolucionService)
    {
        _dbContext = dbContext;
        _pdfResolucionService = pdfResolucionService;
    }

    public async Task<ProcesarReclamosNgcResultadoDto> ProcesarExcelReclamosAsync(IFormFile archivo, CancellationToken cancellationToken = default)
    {
        if (archivo is null || archivo.Length == 0)
        {
            throw new ArgumentException("Debe enviar un archivo Excel válido.");
        }

        var resultado = new ProcesarReclamosNgcResultadoDto
        {
            NombreArchivoEntrada = archivo.FileName
        };

        await using var stream = archivo.OpenReadStream();
        using var workbook = new XLWorkbook(stream);
        var ws = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("El archivo no contiene hojas.");

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow == 0)
        {
            throw new InvalidOperationException("La hoja no tiene datos.");
        }

        var headerRow = DetectarFilaEncabezado(ws, lastRow);
        var headerMap = ConstruirMapaEncabezados(ws, headerRow);

        var colSuministro = BuscarColumna(headerMap, "numerosuministro", "suministro", "nis", "idnroservicio");
        var colCliente = BuscarColumna(headerMap, "cliente", "nombre", "nombrecliente");
        var colDireccion = BuscarColumna(headerMap, "direccion", "direccionprocesal");
        var colPeriodo = BuscarColumna(headerMap, "mesreclamado", "periodoreclamado", "periodo", "mes");
        var colConsumoActual = BuscarColumna(headerMap, "consumoactual", "consumoreclamado", "consumo", "kwh");
        var colConsumoHistorico = BuscarColumna(headerMap, "consumohistorico", "promediohistorico", "promedio12meses");
        var colHistorialLista = BuscarColumna(headerMap, "historialconsumos", "historial");
        var colMotivo = BuscarColumna(headerMap, "motivo", "petitorio", "analisis");

        if (colSuministro == 0 || colPeriodo == 0 || colConsumoActual == 0)
        {
            throw new InvalidOperationException("El archivo debe incluir columnas de suministro, periodo y consumo actual.");
        }

        var filasNgc = new List<(string Suministro, DateTime FechaHora, string TipoTrabajo)>();
        var carpetaCartas = Path.Combine(Directory.GetCurrentDirectory(), "Samples", "CartasContraste");
        var carpetaNgc = Path.Combine(Directory.GetCurrentDirectory(), "Samples", "NGC");
        Directory.CreateDirectory(carpetaCartas);
        Directory.CreateDirectory(carpetaNgc);

        for (var row = headerRow + 1; row <= lastRow; row++)
        {
            resultado.TotalFilasLeidas++;

            try
            {
                var suministro = LeerTexto(ws, row, colSuministro).Trim();
                var cliente = colCliente > 0 ? LeerTexto(ws, row, colCliente).Trim() : "Cliente no informado";
                var direccion = colDireccion > 0 ? LeerTexto(ws, row, colDireccion).Trim() : "Dirección no informada";
                var periodoTexto = LeerTexto(ws, row, colPeriodo).Trim();
                var consumoActualTexto = LeerTexto(ws, row, colConsumoActual).Trim();
                var motivo = colMotivo > 0 ? LeerTexto(ws, row, colMotivo).Trim() : "Exceso de consumo";

                if (string.IsNullOrWhiteSpace(suministro) &&
                    string.IsNullOrWhiteSpace(periodoTexto) &&
                    string.IsNullOrWhiteSpace(consumoActualTexto))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(suministro) ||
                    !TryParsePeriodo(periodoTexto, out var periodo) ||
                    !TryParseDecimalFlexible(consumoActualTexto, out var consumoActual))
                {
                    resultado.TotalErrores++;
                    resultado.Errores.Add($"Fila {row}: datos incompletos o inválidos.");
                    continue;
                }

                var reclamo = await UpsertReclamoAsync(
                    suministro,
                    cliente,
                    periodo,
                    consumoActual,
                    motivo,
                    cancellationToken);

                var historicoDb = await _dbContext.HistoricosConsumo
                    .Where(x => x.NumeroSuministro == suministro && x.Periodo < periodo)
                    .OrderByDescending(x => x.Periodo)
                    .Take(12)
                    .ToListAsync(cancellationToken);

                decimal promedioHistorico;
                if (historicoDb.Count >= 12)
                {
                    promedioHistorico = historicoDb.Average(x => x.ConsumoKwh);
                }
                else if (colConsumoHistorico > 0 && TryParseDecimalFlexible(LeerTexto(ws, row, colConsumoHistorico), out var historicoPromedio))
                {
                    promedioHistorico = historicoPromedio;
                }
                else if (colHistorialLista > 0 && TryParseHistorialPromedio(LeerTexto(ws, row, colHistorialLista), out var historicoListaPromedio))
                {
                    promedioHistorico = historicoListaPromedio;
                }
                else
                {
                    promedioHistorico = 0;
                }

                var variacion = promedioHistorico > 0
                    ? ((consumoActual - promedioHistorico) / promedioHistorico) * 100
                    : 0;

                var casosSimilares = await _dbContext.EvaluacionesReclamo
                    .Include(x => x.Reclamo)
                    .Where(x => x.Reclamo.NumeroSuministro == suministro &&
                                (x.Resultado == ResultadoEvaluacion.Excede40 || x.Resultado == ResultadoEvaluacion.Fundado))
                    .CountAsync(cancellationToken);

                var esExcedente = promedioHistorico > 0 && (variacion > 40 || (variacion > 25 && casosSimilares >= 2));
                var requiereContraste = esExcedente;
                var resultadoEvaluacion = esExcedente ? ResultadoEvaluacion.Excede40 : ResultadoEvaluacion.Infundado;

                var evaluacion = await _dbContext.EvaluacionesReclamo
                    .FirstOrDefaultAsync(x => x.ReclamoId == reclamo.Id, cancellationToken);

                if (evaluacion is null)
                {
                    evaluacion = new EvaluacionReclamo { ReclamoId = reclamo.Id };
                    _dbContext.EvaluacionesReclamo.Add(evaluacion);
                }

                evaluacion.FechaEvaluacion = DateTime.UtcNow;
                evaluacion.PromedioUltimos12Periodos = promedioHistorico;
                evaluacion.PromedioCalculado = promedioHistorico;
                evaluacion.ConsumoPeriodoReclamado = consumoActual;
                evaluacion.VariacionPorcentual = variacion;
                evaluacion.SuperaCuarentaPorciento = variacion > 40;
                evaluacion.TieneLecturasCero = false;
                evaluacion.ErrorDetectado = promedioHistorico <= 0;
                evaluacion.RequiereContraste = requiereContraste;
                evaluacion.ReglaVersion = "NGC-v1";
                evaluacion.Resultado = resultadoEvaluacion;
                evaluacion.Observaciones = esExcedente
                    ? "Reclamo EXCEDENTE: pasa a contraste del medidor."
                    : "Reclamo NO EXCEDENTE: se resuelve sin contraste.";

                reclamo.Estado = EstadoReclamo.Resuelto;
                reclamo.ClasificacionAutomatica = resultadoEvaluacion;
                reclamo.ResultadoFinal = resultadoEvaluacion;
                reclamo.MontoRefacturado = esExcedente ? Math.Round(Math.Max(consumoActual - promedioHistorico, 0) * 0.85m, 2) : 0;

                DateTime? fechaHoraContraste = null;
                string? tipoTrabajo = null;
                string? cartaRuta = null;

                if (esExcedente)
                {
                    var programacion = await ProgramarContrasteAsync(reclamo.Id, cancellationToken);
                    fechaHoraContraste = programacion.FechaHora;
                    tipoTrabajo = programacion.TipoTrabajo;

                    var cartaBytes = await _pdfResolucionService.GenerarCartaContrasteAsync(
                        reclamo.NumeroSuministro,
                        reclamo.ClienteNombre,
                        string.IsNullOrWhiteSpace(direccion) ? "Dirección no informada" : direccion,
                        programacion.FechaHora,
                        cancellationToken);

                    var cartaNombre = $"carta-contraste-{reclamo.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
                    cartaRuta = Path.Combine(carpetaCartas, cartaNombre);
                    await File.WriteAllBytesAsync(cartaRuta, cartaBytes, cancellationToken);

                    filasNgc.Add((reclamo.NumeroSuministro, programacion.FechaHora, programacion.TipoTrabajo));
                }

                await _dbContext.SaveChangesAsync(cancellationToken);

                resultado.TotalProcesadas++;
                if (esExcedente)
                {
                    resultado.TotalExcedentes++;
                }
                else
                {
                    resultado.TotalNoExcedentes++;
                }

                resultado.Casos.Add(new CasoProcesadoNgcDto
                {
                    FilaExcel = row,
                    ReclamoId = reclamo.Id,
                    NumeroSuministro = reclamo.NumeroSuministro,
                    Cliente = reclamo.ClienteNombre,
                    Clasificacion = esExcedente ? "EXCEDENTE" : "NO EXCEDENTE",
                    ConsumoActualKwh = consumoActual,
                    PromedioHistoricoKwh = promedioHistorico,
                    VariacionPorcentual = variacion,
                    CasosSimilaresPrevios = casosSimilares,
                    RequiereContraste = requiereContraste,
                    FechaHoraContraste = fechaHoraContraste,
                    TipoTrabajo = tipoTrabajo,
                    CartaRuta = cartaRuta,
                    Observacion = evaluacion.Observaciones
                });
            }
            catch (Exception ex)
            {
                resultado.TotalErrores++;
                resultado.Errores.Add($"Fila {row}: {ex.Message}");
            }
        }

        if (filasNgc.Count > 0)
        {
            var nombreNgc = $"ngc-ordenes-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx";
            var rutaNgc = Path.Combine(carpetaNgc, nombreNgc);
            GenerarExcelNgc(rutaNgc, filasNgc);
            resultado.ArchivoNgcNombre = nombreNgc;
            resultado.ArchivoNgcRuta = rutaNgc;
        }

        return resultado;
    }

    private async Task<Reclamo> UpsertReclamoAsync(
        string suministro,
        string cliente,
        DateTime periodo,
        decimal consumo,
        string motivo,
        CancellationToken cancellationToken)
    {
        var existente = await _dbContext.Reclamos
            .FirstOrDefaultAsync(x =>
                x.NumeroSuministro == suministro &&
                x.PeriodoReclamado.Date == periodo.Date &&
                x.TipoReclamo == TipoReclamo.ExcesoConsumo,
                cancellationToken);

        if (existente is not null)
        {
            existente.ClienteNombre = string.IsNullOrWhiteSpace(cliente) ? existente.ClienteNombre : cliente;
            existente.ConsumoPeriodoReclamado = consumo;
            existente.Motivo = motivo;
            existente.Resolutor = "Automático NGC";
            existente.Estado = EstadoReclamo.EnEvaluacion;
            return existente;
        }

        var reclamo = new Reclamo
        {
            NumeroSuministro = suministro,
            ClienteNombre = string.IsNullOrWhiteSpace(cliente) ? "Cliente no informado" : cliente,
            FechaRegistro = DateTime.UtcNow,
            PeriodoReclamado = periodo,
            TipoReclamo = TipoReclamo.ExcesoConsumo,
            Estado = EstadoReclamo.EnEvaluacion,
            ConsumoPeriodoReclamado = consumo,
            Motivo = motivo,
            Resolutor = "Automático NGC"
        };

        _dbContext.Reclamos.Add(reclamo);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return reclamo;
    }

    private async Task<(DateTime FechaHora, string TipoTrabajo)> ProgramarContrasteAsync(int reclamoId, CancellationToken cancellationToken)
    {
        var desde = DateTime.Today.AddDays(2);
        var hasta = DateTime.Today.AddDays(30);

        var ordenes = await _dbContext.OrdenesTrabajo
            .Where(x => x.FechaVisita.HasValue && x.FechaVisita.Value.Date >= desde && x.FechaVisita.Value.Date <= hasta)
            .ToListAsync(cancellationToken);

        for (var fecha = desde; fecha <= hasta; fecha = fecha.AddDays(1))
        {
            var delDia = ordenes.Count(x => x.FechaVisita!.Value.Date == fecha.Date);
            if (delDia >= MaxContrastesPorDia)
            {
                continue;
            }

            var slot = Slots[delDia % Slots.Length];
            var tecnico = Tecnicos[delDia % Tecnicos.Length];
            var fechaHora = fecha.Date.Add(slot);
            var tipoTrabajo = $"Contraste de medidor - {tecnico}";

            var ordenExistente = await _dbContext.OrdenesTrabajo
                .FirstOrDefaultAsync(x => x.ReclamoId == reclamoId, cancellationToken);

            if (ordenExistente is null)
            {
                _dbContext.OrdenesTrabajo.Add(new OrdenTrabajo
                {
                    ReclamoId = reclamoId,
                    NumeroOrden = $"OT-NGC-{DateTime.UtcNow:yyyyMMddHHmmss}-{reclamoId}",
                    FechaGeneracion = DateTime.UtcNow,
                    FechaVisita = fechaHora,
                    ActaGenerada = true,
                    Estado = "Programado",
                    TipoTrabajo = tipoTrabajo
                });
            }
            else
            {
                ordenExistente.FechaVisita = fechaHora;
                ordenExistente.Estado = "Programado";
                ordenExistente.TipoTrabajo = tipoTrabajo;
                ordenExistente.ActaGenerada = true;
            }

            return (fechaHora, tipoTrabajo);
        }

        throw new InvalidOperationException("No hay disponibilidad para programar contraste dentro de los próximos 30 días.");
    }

    private static void GenerarExcelNgc(string rutaSalida, IReadOnlyCollection<(string Suministro, DateTime FechaHora, string TipoTrabajo)> filas)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("CargaNGC");

        ws.Cell(1, 1).Value = "NumeroSuministro";
        ws.Cell(1, 2).Value = "FechaContraste";
        ws.Cell(1, 3).Value = "HoraContraste";
        ws.Cell(1, 4).Value = "TipoTrabajo";
        ws.Range(1, 1, 1, 4).Style.Font.Bold = true;

        var row = 2;
        foreach (var item in filas)
        {
            ws.Cell(row, 1).Value = item.Suministro;
            ws.Cell(row, 2).Value = item.FechaHora.ToString("yyyy-MM-dd");
            ws.Cell(row, 3).Value = item.FechaHora.ToString("HH:mm");
            ws.Cell(row, 4).Value = item.TipoTrabajo;
            row++;
        }

        ws.Columns().AdjustToContents();
        workbook.SaveAs(rutaSalida);
    }

    private static int DetectarFilaEncabezado(IXLWorksheet worksheet, int lastRow)
    {
        var top = Math.Min(lastRow, 30);
        for (var row = 1; row <= top; row++)
        {
            var headers = worksheet.Row(row).CellsUsed().Select(x => Normalizar(x.GetString())).ToList();
            if (headers.Count == 0)
            {
                continue;
            }

            var okSuministro = headers.Any(x => x.Contains("suministro") || x.Contains("nis") || x.Contains("servicio"));
            var okConsumo = headers.Any(x => x.Contains("consumo") || x.Contains("kwh"));
            if (okSuministro && okConsumo)
            {
                return row;
            }
        }

        return 1;
    }

    private static Dictionary<string, int> ConstruirMapaEncabezados(IXLWorksheet worksheet, int headerRow)
    {
        var map = new Dictionary<string, int>();
        var maxCol = worksheet.Row(headerRow).LastCellUsed()?.Address.ColumnNumber ?? 0;
        for (var col = 1; col <= maxCol; col++)
        {
            var key = Normalizar(worksheet.Cell(headerRow, col).GetString());
            if (!string.IsNullOrWhiteSpace(key) && !map.ContainsKey(key))
            {
                map[key] = col;
            }
        }

        return map;
    }

    private static int BuscarColumna(Dictionary<string, int> map, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            var normalized = Normalizar(alias);
            if (map.TryGetValue(normalized, out var idx))
            {
                return idx;
            }

            var contains = map.FirstOrDefault(x => x.Key.Contains(normalized));
            if (!string.IsNullOrWhiteSpace(contains.Key))
            {
                return contains.Value;
            }
        }

        return 0;
    }

    private static string LeerTexto(IXLWorksheet worksheet, int row, int col)
    {
        return col <= 0 ? string.Empty : worksheet.Cell(row, col).GetString();
    }

    private static bool TryParsePeriodo(string value, out DateTime periodo)
    {
        var formats = new[] { "yyyy-MM-dd", "dd/MM/yyyy", "MM/yyyy", "M/yyyy", "yyyy-MM", "yyyyMM", "MM-yyyy" };

        if (DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out periodo))
        {
            periodo = new DateTime(periodo.Year, periodo.Month, 1);
            return true;
        }

        if (DateTime.TryParse(value, new CultureInfo("es-PE"), DateTimeStyles.None, out periodo) ||
            DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out periodo))
        {
            periodo = new DateTime(periodo.Year, periodo.Month, 1);
            return true;
        }

        periodo = default;
        return false;
    }

    private static bool TryParseDecimalFlexible(string value, out decimal number)
    {
        if (decimal.TryParse(value, NumberStyles.Any, new CultureInfo("es-PE"), out number) ||
            decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out number))
        {
            return true;
        }

        var clean = (value ?? string.Empty).Replace(" ", string.Empty).Replace(".", string.Empty).Replace(",", ".");
        return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out number);
    }

    private static bool TryParseHistorialPromedio(string value, out decimal promedio)
    {
        promedio = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var tokens = value
            .Split(new[] { ',', ';', '|', '/', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .ToList();

        var consumos = new List<decimal>();
        foreach (var token in tokens)
        {
            if (TryParseDecimalFlexible(token, out var parsed))
            {
                consumos.Add(parsed);
            }
        }

        if (consumos.Count == 0)
        {
            return false;
        }

        promedio = consumos.Average();
        return true;
    }

    private static string Normalizar(string value)
    {
        return (value ?? string.Empty)
            .Trim()
            .ToLowerInvariant()
            .Replace("á", "a")
            .Replace("é", "e")
            .Replace("í", "i")
            .Replace("ó", "o")
            .Replace("ú", "u")
            .Replace("ñ", "n")
            .Replace("_", string.Empty)
            .Replace("-", string.Empty)
            .Replace(" ", string.Empty);
    }
}
