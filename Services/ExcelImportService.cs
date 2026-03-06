using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SistemaReclamos.Data;
using SistemaReclamos.DTOs;
using SistemaReclamos.Models;
using System.Globalization;

namespace SistemaReclamos.Services;

public class ExcelImportService : IExcelImportService
{
    private readonly ReclamosDbContext _dbContext;
    private const int MaxErroresDetalle = 250;

    public ExcelImportService(ReclamosDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ImportExcelResultadoDto> ImportarHistoricoAsync(IFormFile archivo, CancellationToken cancellationToken = default)
    {
        return await ImportarHistoricoInternoAsync(archivo, cancellationToken);
    }

    public async Task<ImportExcelResultadoDto> ImportarHistoricosAsync(IEnumerable<IFormFile> archivos, CancellationToken cancellationToken = default)
    {
        var archivosLista = archivos
            .Where(x => x is not null)
            .ToList();

        if (archivosLista.Count == 0)
        {
            throw new ArgumentException("Debe enviar al menos un archivo Excel.");
        }

        var resultadoTotal = new ImportExcelResultadoDto();
        var analisisCruce = new List<AnalisisCruceArchivo>();

        foreach (var archivo in archivosLista)
        {
            try
            {
                analisisCruce.Add(AnalizarArchivoParaCruce(archivo));
            }
            catch (Exception ex)
            {
                resultadoTotal.Errores.Add($"[{archivo.FileName}] No se pudo analizar para cruce: {ex.Message}");
            }
        }

        if (analisisCruce.Count >= 2)
        {
            resultadoTotal.Cruce = ConstruirCruce(analisisCruce[0], analisisCruce[1]);
        }

        foreach (var archivo in archivosLista)
        {
            try
            {
                var parcial = await ImportarHistoricoInternoAsync(archivo, cancellationToken);

                resultadoTotal.RegistrosInsertados += parcial.RegistrosInsertados;
                resultadoTotal.RegistrosOmitidos += parcial.RegistrosOmitidos;
                resultadoTotal.Errores.AddRange(parcial.Errores.Select(x => $"[{archivo.FileName}] {x}"));
                resultadoTotal.Archivos.Add(new ImportExcelArchivoDetalleDto
                {
                    NombreArchivo = archivo.FileName,
                    RegistrosInsertados = parcial.RegistrosInsertados,
                    RegistrosOmitidos = parcial.RegistrosOmitidos,
                    Errores = parcial.Errores
                });
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                var mensaje = ex.Message;
                resultadoTotal.Errores.Add($"[{archivo.FileName}] {mensaje}");
                resultadoTotal.Archivos.Add(new ImportExcelArchivoDetalleDto
                {
                    NombreArchivo = archivo.FileName,
                    RegistrosInsertados = 0,
                    RegistrosOmitidos = 0,
                    Errores = new List<string> { mensaje }
                });
            }
        }

        if (resultadoTotal.Errores.Count > MaxErroresDetalle)
        {
            resultadoTotal.Errores = resultadoTotal.Errores
                .Take(MaxErroresDetalle)
                .ToList();
        }

        return resultadoTotal;
    }

    public async Task<Anexo3AnalisisResultadoDto> AnalizarAnexo3Async(IFormFile archivo, CancellationToken cancellationToken = default)
    {
        if (archivo is null || archivo.Length == 0)
        {
            throw new ArgumentException("El archivo Excel está vacío o no fue enviado.");
        }

        var carpetaSalida = Path.Combine(Directory.GetCurrentDirectory(), "Samples", "AnalisisAnexo3");
        Directory.CreateDirectory(carpetaSalida);

        var nombreBase = Path.GetFileNameWithoutExtension(archivo.FileName);
        var extension = Path.GetExtension(archivo.FileName);
        var marcaTiempo = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var nombreCopia = $"{nombreBase}-anexo3-{marcaTiempo}{extension}";
        var rutaCopia = Path.Combine(carpetaSalida, nombreCopia);

        await using (var fileStream = File.Create(rutaCopia))
        {
            await archivo.CopyToAsync(fileStream, cancellationToken);
        }

        using var workbook = new XLWorkbook(rutaCopia);
        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("El archivo no contiene hojas para procesar.");

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow == 0)
        {
            throw new InvalidOperationException("La hoja Excel no tiene datos.");
        }

        var headerRow = DetectarFilaEncabezadoAnexo3(worksheet, lastRow);
        var headerMap = ConstruirMapaEncabezados(worksheet, headerRow);
        var maxCol = worksheet.Row(headerRow).LastCellUsed()?.Address.ColumnNumber ?? 0;
        var columnasOriginales = ObtenerEncabezadosOriginales(worksheet, headerRow, maxCol);

        var colSuministro = BuscarColumna(headerMap, "numerosuministro", "suministro", "nis", "idnroservicio", "servicio");
        var colPeriodo = BuscarColumna(headerMap, "periodo", "periodofacturacion", "periodosreclamo", "mes", "fecha");
        var colConsumo = BuscarColumna(headerMap, "consumokwh", "consumo", "kwh", "consumoreclamado");
        var colFechaLectura = BuscarColumna(headerMap, "fechalectura", "fechalectura1", "fechalectura2", "fechalectura3");
        var colTipoLectura = BuscarColumna(headerMap, "tipolectura", "lecturatipo", "real", "estimada");
        var colEstadoReclamo = BuscarColumna(headerMap, "estadoreclamo", "estadoacuerdo", "estadosolucion", "estado");
        var colMontoFacturado = BuscarColumna(headerMap, "montofacturado", "montoreclamo", "importe", "monto");
        var colCodigoMedidor = BuscarColumna(headerMap, "codigomedidor", "seriemedidor", "nromedidor", "medidor");

        var resultado = new Anexo3AnalisisResultadoDto
        {
            NombreArchivoOriginal = archivo.FileName,
            NombreArchivoCopia = nombreCopia,
            RutaCopia = rutaCopia,
            HojaProcesada = worksheet.Name,
            ColumnasDetectadas = columnasOriginales,
            CamposObjetivo = new CamposObjetivoAnexo3Dto
            {
                NumeroSuministro = colSuministro > 0,
                PeriodoFacturacion = colPeriodo > 0,
                ConsumoKwh = colConsumo > 0,
                FechaLectura = colFechaLectura > 0,
                TipoLectura = colTipoLectura > 0,
                EstadoReclamo = colEstadoReclamo > 0,
                MontoFacturado = colMontoFacturado > 0,
                CodigoMedidor = colCodigoMedidor > 0
            }
        };

        var filas = new List<FilaTrabajoAnexo3>();
        var filasVacias = 0;
        var filasTotales = 0;
        var filasConsumoNoNumerico = 0;

        for (var row = headerRow + 1; row <= lastRow; row++)
        {
            var valores = new List<XLCellValue>(maxCol);
            var textos = new List<string>(maxCol);

            for (var col = 1; col <= maxCol; col++)
            {
                var cell = worksheet.Cell(row, col);
                valores.Add(cell.Value);
                textos.Add(cell.GetString().Trim());
            }

            if (textos.All(string.IsNullOrWhiteSpace))
            {
                filasVacias++;
                continue;
            }

            if (EsFilaTotal(textos))
            {
                filasTotales++;
                continue;
            }

            var numeroSuministro = colSuministro > 0 ? LeerTexto(worksheet, row, colSuministro).Trim() : string.Empty;
            var periodoTexto = colPeriodo > 0 ? LeerTexto(worksheet, row, colPeriodo).Trim() : string.Empty;
            var consumoTexto = colConsumo > 0 ? LeerTexto(worksheet, row, colConsumo).Trim() : string.Empty;

            DateTime? periodo = null;
            if (!string.IsNullOrWhiteSpace(periodoTexto) && TryParsePeriodo(periodoTexto, out var periodoParsed))
            {
                periodo = new DateTime(periodoParsed.Year, periodoParsed.Month, 1);
            }

            decimal? consumo = null;
            if (!string.IsNullOrWhiteSpace(consumoTexto))
            {
                if (TryParseDecimalFlexible(consumoTexto, out var consumoParsed))
                {
                    consumo = consumoParsed;
                }
                else
                {
                    filasConsumoNoNumerico++;
                }
            }

            filas.Add(new FilaTrabajoAnexo3
            {
                NumeroSuministro = numeroSuministro,
                Periodo = periodo,
                Consumo = consumo,
                ValoresOriginales = valores
            });
        }

        resultado.FilasVaciasEliminadas = filasVacias;
        resultado.FilasTotalesEliminadas = filasTotales;
        resultado.FilasConsumoNoNumerico = filasConsumoNoNumerico;

        filas = filas
            .OrderBy(x => x.NumeroSuministro)
            .ThenBy(x => x.Periodo ?? DateTime.MaxValue)
            .ToList();

        if (filas.Count == 0)
        {
            workbook.Save();
            resultado.Advertencias.Add("No quedaron filas útiles tras limpieza (vacías/totales). Se devolvió la copia sin análisis adicional.");
            return resultado;
        }

        var suministrosConFilas = filas
            .Where(x => !string.IsNullOrWhiteSpace(x.NumeroSuministro))
            .GroupBy(x => x.NumeroSuministro)
            .ToDictionary(g => g.Key, g => g.Count());

        resultado.SuministrosUnicos = suministrosConFilas.Count;
        resultado.GranularidadInferida = suministrosConFilas.Values.Any(v => v > 1)
            ? "Por periodo"
            : "Por suministro";

        var periodosUnicos = filas
            .Where(x => x.Periodo.HasValue)
            .Select(x => x.Periodo!.Value.ToString("yyyy-MM"))
            .Distinct()
            .Count();

        resultado.PeriodosUnicos = periodosUnicos;

        var suministrosCon12 = 0;

        foreach (var grupo in filas
                     .Where(x => !string.IsNullOrWhiteSpace(x.NumeroSuministro))
                     .GroupBy(x => x.NumeroSuministro))
        {
            var historialConsumo = new List<decimal>();
            var periodosDistintos = new HashSet<string>();

            foreach (var fila in grupo.OrderBy(x => x.Periodo ?? DateTime.MaxValue))
            {
                if (fila.Periodo.HasValue)
                {
                    periodosDistintos.Add(fila.Periodo.Value.ToString("yyyy-MM"));
                }

                fila.Tiene12Meses = historialConsumo.Count >= 12;

                if (fila.Tiene12Meses)
                {
                    fila.Promedio12Meses = historialConsumo.TakeLast(12).Average();
                }

                if (fila.Promedio12Meses.HasValue && fila.Promedio12Meses > 0 && fila.Consumo.HasValue)
                {
                    fila.Variacion = (fila.Consumo.Value - fila.Promedio12Meses.Value) / fila.Promedio12Meses.Value;
                    fila.Excede40 = fila.Variacion > 0.40m;
                }

                if (historialConsumo.Count > 0 && fila.Consumo.HasValue)
                {
                    var consumoAnterior = historialConsumo.Last();
                    fila.PosibleLecturaCero = consumoAnterior == 0 && fila.Consumo.Value > 0;
                }

                fila.ErrorFacturacion = fila.PosibleLecturaCero;
                fila.Clasificacion = CalcularClasificacion(fila);

                if (fila.Consumo.HasValue)
                {
                    historialConsumo.Add(fila.Consumo.Value);
                }
            }

            if (periodosDistintos.Count >= 12)
            {
                suministrosCon12++;
            }
        }

        resultado.SuministrosCon12Meses = suministrosCon12;
        resultado.TraeDoceMesesPorSuministro = suministrosCon12 > 0;
        resultado.SoloMesReclamado = periodosUnicos <= 1;
        resultado.FilasAnalizadas = filas.Count;

        if (!resultado.CamposObjetivo.ConsumoKwh)
        {
            resultado.Advertencias.Add("No se detectó columna de consumo (kWh). El cálculo de variación y exceso 40% quedará incompleto.");
        }

        if (!resultado.TraeDoceMesesPorSuministro)
        {
            resultado.Advertencias.Add("No se detectan 12 periodos históricos por suministro dentro del archivo analizado.");
        }

        var rowsToDelete = worksheet.Rows(headerRow + 1, lastRow).ToList();
        foreach (var row in rowsToDelete)
        {
            row.Delete();
        }

        var currentRow = headerRow + 1;
        foreach (var fila in filas)
        {
            for (var col = 1; col <= maxCol; col++)
            {
                worksheet.Cell(currentRow, col).Value = fila.ValoresOriginales[col - 1];
            }

            currentRow++;
        }

        var colPromedio = maxCol + 1;
        var colVariacion = maxCol + 2;
        var colExcede40 = maxCol + 3;
        var colTiene12 = maxCol + 4;
        var colLecturaCero = maxCol + 5;
        var colErrorFacturacion = maxCol + 6;
        var colClasificacion = maxCol + 7;

        worksheet.Cell(headerRow, colPromedio).Value = "Promedio 12 meses";
        worksheet.Cell(headerRow, colVariacion).Value = "Variación %";
        worksheet.Cell(headerRow, colExcede40).Value = "Excede 40%";
        worksheet.Cell(headerRow, colTiene12).Value = "Tiene 12 meses";
        worksheet.Cell(headerRow, colLecturaCero).Value = "Posible lectura cero";
        worksheet.Cell(headerRow, colErrorFacturacion).Value = "ErrorFacturacion";
        worksheet.Cell(headerRow, colClasificacion).Value = "Clasificación automática";

        for (var i = 0; i < filas.Count; i++)
        {
            var row = headerRow + 1 + i;
            var fila = filas[i];

            worksheet.Cell(row, colPromedio).Value = fila.Promedio12Meses.HasValue
                ? decimal.Round(fila.Promedio12Meses.Value, 4)
                : string.Empty;

            worksheet.Cell(row, colVariacion).Value = fila.Variacion.HasValue
                ? decimal.Round(fila.Variacion.Value, 6)
                : string.Empty;

            worksheet.Cell(row, colExcede40).Value = fila.Excede40 ? "SI" : "NO";
            worksheet.Cell(row, colTiene12).Value = fila.Tiene12Meses ? "SI" : "NO";
            worksheet.Cell(row, colLecturaCero).Value = fila.PosibleLecturaCero ? "SI" : "NO";
            worksheet.Cell(row, colErrorFacturacion).Value = fila.ErrorFacturacion ? "SI" : "NO";
            worksheet.Cell(row, colClasificacion).Value = fila.Clasificacion;
        }

        worksheet.Column(colVariacion).Style.NumberFormat.Format = "0.00%";
        worksheet.Columns(1, colClasificacion).AdjustToContents();

        resultado.ClasificacionResumen = filas
            .GroupBy(x => x.Clasificacion)
            .ToDictionary(g => g.Key, g => g.Count());

        workbook.Save();
        return resultado;
    }

    private async Task<ImportExcelResultadoDto> ImportarHistoricoInternoAsync(IFormFile archivo, CancellationToken cancellationToken)
    {
        if (archivo.Length == 0)
        {
            throw new ArgumentException("El archivo Excel está vacío.");
        }

        var resultado = new ImportExcelResultadoDto();
        var registros = new List<HistoricoConsumo>();

        await using var stream = archivo.OpenReadStream();
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("El archivo no contiene hojas para procesar.");

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow == 0)
        {
            throw new InvalidOperationException("La hoja Excel no tiene datos.");
        }

        var headerRow = DetectarFilaEncabezado(worksheet, lastRow);
        var headerMap = ConstruirMapaEncabezados(worksheet, headerRow);

        var colSuministro = BuscarColumna(headerMap, "numerosuministro", "suministro", "nis", "codigo suministro", "nro suministro");
        var colPeriodo = BuscarColumna(headerMap, "periodo", "periodo facturado", "mes", "fecha", "periodo de consumo");
        var colConsumo = BuscarColumna(headerMap, "consumokwh", "consumo", "kwh", "consumo kwh", "consumo facturado");
        var colLecturaInicial = BuscarColumna(headerMap, "lecturainicial", "lectura anterior", "lecturaanterior", "lectura previa");
        var colLecturaFinal = BuscarColumna(headerMap, "lecturafinal", "lectura actual", "lecturaactual", "lectura tomada");
        var colTipoLectura = BuscarColumna(headerMap, "tipolectura", "tipo lectura");
        var colMedidorTipo = BuscarColumna(headerMap, "medidortipo", "tipo medidor", "ubicacion medidor");
        var colCambioMedidor = BuscarColumna(headerMap, "cambiomedidor", "cambio medidor");

        if (colSuministro == 0 || colPeriodo == 0 || colConsumo == 0)
        {
            var faltantes = ObtenerColumnasMinimasFaltantes(colSuministro, colPeriodo, colConsumo);
            var encabezadosDetectados = headerMap.Count == 0
                ? "(sin encabezados detectados)"
                : string.Join(", ", headerMap.Keys.OrderBy(x => x));

            throw new InvalidOperationException(
                $"No se identificaron columnas mínimas requeridas. Faltan: {string.Join(", ", faltantes)}. " +
                $"Encabezados detectados: {encabezadosDetectados}. " +
                "Mínimas esperadas: NumeroSuministro, Periodo, ConsumoKwh.");
        }

        for (var row = headerRow + 1; row <= lastRow; row++)
        {
            try
            {
                var numeroSuministro = LeerTexto(worksheet, row, colSuministro).Trim();
                var periodoTexto = LeerTexto(worksheet, row, colPeriodo).Trim();
                var consumoTexto = LeerTexto(worksheet, row, colConsumo).Trim();
                var lecturaInicialTexto = colLecturaInicial > 0 ? LeerTexto(worksheet, row, colLecturaInicial).Trim() : string.Empty;
                var lecturaFinalTexto = colLecturaFinal > 0 ? LeerTexto(worksheet, row, colLecturaFinal).Trim() : string.Empty;
                var tipoLectura = colTipoLectura > 0 ? LeerTexto(worksheet, row, colTipoLectura).Trim() : string.Empty;
                var medidorTipo = colMedidorTipo > 0 ? LeerTexto(worksheet, row, colMedidorTipo).Trim() : string.Empty;
                var cambioMedidorTexto = colCambioMedidor > 0 ? LeerTexto(worksheet, row, colCambioMedidor).Trim() : string.Empty;

                if (string.IsNullOrWhiteSpace(numeroSuministro) && string.IsNullOrWhiteSpace(periodoTexto) && string.IsNullOrWhiteSpace(consumoTexto))
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(numeroSuministro) ||
                    !TryParsePeriodo(periodoTexto, out var periodo) ||
                    !TryParseDecimalFlexible(consumoTexto, out var consumo))
                {
                    resultado.RegistrosOmitidos++;
                    AgregarError(resultado, $"Fila {row}: datos inválidos o incompletos.");
                    continue;
                }

                var lecturaInicial = 0m;
                var lecturaFinal = 0m;

                if (!string.IsNullOrWhiteSpace(lecturaInicialTexto))
                {
                    TryParseDecimalFlexible(lecturaInicialTexto, out lecturaInicial);
                }

                if (!string.IsNullOrWhiteSpace(lecturaFinalTexto))
                {
                    TryParseDecimalFlexible(lecturaFinalTexto, out lecturaFinal);
                }

                if (lecturaInicial <= 0 && lecturaFinal <= 0)
                {
                    lecturaInicial = Math.Max(consumo - 1, 0);
                    lecturaFinal = lecturaInicial + consumo;
                }

                if (consumo < 0 || lecturaInicial < 0 || lecturaFinal < 0)
                {
                    resultado.RegistrosOmitidos++;
                    AgregarError(resultado, $"Fila {row}: valores negativos no permitidos.");
                    continue;
                }

                var cambioMedidor = string.Equals(cambioMedidorTexto, "true", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(cambioMedidorTexto, "si", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(cambioMedidorTexto, "sí", StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(cambioMedidorTexto, "1", StringComparison.OrdinalIgnoreCase);

                var lectura = lecturaFinal - lecturaInicial;
                if (lectura < 0)
                {
                    lectura = 0;
                }

                registros.Add(new HistoricoConsumo
                {
                    NumeroSuministro = numeroSuministro,
                    Periodo = periodo,
                    Lectura = lectura,
                    ConsumoKwh = consumo,
                    LecturaInicial = lecturaInicial,
                    LecturaFinal = lecturaFinal,
                    TipoLectura = string.IsNullOrWhiteSpace(tipoLectura) ? "Real" : tipoLectura,
                    MedidorTipo = string.IsNullOrWhiteSpace(medidorTipo) ? "Interior" : medidorTipo,
                    CambioMedidor = cambioMedidor
                });
            }
            catch (Exception ex)
            {
                resultado.RegistrosOmitidos++;
                AgregarError(resultado, $"Fila {row}: error al procesar ({ex.Message}).");
            }
        }

        if (registros.Count > 0)
        {
            var claves = registros
                .Select(x => new { x.NumeroSuministro, x.Periodo })
                .Distinct()
                .ToList();

            var suministros = claves
                .Select(x => x.NumeroSuministro)
                .Distinct()
                .ToList();

            var existentes = await _dbContext.HistoricosConsumo
                .Where(x => suministros.Contains(x.NumeroSuministro))
                .Select(x => new { x.NumeroSuministro, x.Periodo })
                .ToListAsync(cancellationToken);

            var existentesSet = existentes
                .Select(x => $"{x.NumeroSuministro}|{x.Periodo:yyyy-MM-dd}")
                .ToHashSet();

            var nuevos = registros
                .Where(x => !existentesSet.Contains($"{x.NumeroSuministro}|{x.Periodo:yyyy-MM-dd}"))
                .ToList();

            resultado.RegistrosOmitidos += registros.Count - nuevos.Count;

            await _dbContext.HistoricosConsumo.AddRangeAsync(nuevos, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            resultado.RegistrosInsertados = nuevos.Count;
        }

        return resultado;
    }

    private static int DetectarFilaEncabezado(IXLWorksheet worksheet, int lastRow)
    {
        var top = Math.Min(lastRow, 40);

        for (var row = 1; row <= top; row++)
        {
            var textos = worksheet.Row(row)
                .CellsUsed()
                .Select(c => Normalizar(c.GetString()))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();

            if (textos.Count == 0)
            {
                continue;
            }

            var hitSuministro = textos.Any(x => x.Contains("suministro") || x.Contains("nis"));
            var hitPeriodo = textos.Any(x => x.Contains("periodo") || x.Contains("mes") || x.Contains("fecha"));
            var hitConsumo = textos.Any(x => x.Contains("consumo") || x.Contains("kwh"));

            if ((hitSuministro && hitPeriodo) || (hitSuministro && hitConsumo) || (hitPeriodo && hitConsumo))
            {
                return row;
            }
        }

        return 1;
    }

    private static int DetectarFilaEncabezadoAnexo3(IXLWorksheet worksheet, int lastRow)
    {
        var top = Math.Min(lastRow, 40);
        var mejorFila = 1;
        var mejorScore = int.MinValue;

        for (var row = 1; row <= top; row++)
        {
            var celdas = worksheet.Row(row)
                .CellsUsed()
                .Select(c => c.GetString().Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();

            if (celdas.Count < 3)
            {
                continue;
            }

            var keywords = celdas.Count(c =>
            {
                var normal = Normalizar(c);
                return normal.Contains("suministro")
                       || normal.Contains("servicio")
                       || normal.Contains("periodo")
                       || normal.Contains("consumo")
                       || normal.Contains("kwh")
                       || normal.Contains("reclamo")
                       || normal.Contains("monto")
                       || normal.Contains("medidor")
                       || normal.Contains("lectura")
                       || normal.Contains("fecha")
                       || normal.Contains("estado");
            });

            var score = (celdas.Count * 2) + (keywords * 10);

            if (score > mejorScore)
            {
                mejorScore = score;
                mejorFila = row;
            }
        }

        return mejorFila;
    }

    private static List<string> ObtenerEncabezadosOriginales(IXLWorksheet worksheet, int headerRow, int maxCol)
    {
        var encabezados = new List<string>();

        for (var col = 1; col <= maxCol; col++)
        {
            var valor = worksheet.Cell(headerRow, col).GetString().Trim();
            if (!string.IsNullOrWhiteSpace(valor))
            {
                encabezados.Add(valor);
            }
        }

        return encabezados;
    }

    private static bool EsFilaTotal(IReadOnlyList<string> textos)
    {
        if (textos.Count == 0)
        {
            return false;
        }

        var joined = string.Join(" ", textos)
            .Trim()
            .ToLowerInvariant();

        return joined.StartsWith("total")
               || joined.StartsWith("subtotal")
               || joined.Contains(" total ")
               || joined.Contains(" subtotal ");
    }

    private static string CalcularClasificacion(FilaTrabajoAnexo3 fila)
    {
        if (fila.ErrorFacturacion)
        {
            return "FUNDADO";
        }

        if (!fila.Tiene12Meses)
        {
            return "NO CUMPLE CRITERIO";
        }

        if (fila.Variacion.HasValue && fila.Variacion.Value > 0.40m)
        {
            return "EXCEDE 40% - CONTRASTE";
        }

        return "INFUNDADO";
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

        if (map.Count == 0)
        {
            map["numerosuministro"] = 1;
            map["periodo"] = 2;
            map["consumo"] = 3;
            map["lecturainicial"] = 4;
            map["lecturafinal"] = 5;
        }

        return map;
    }

    private static int BuscarColumna(Dictionary<string, int> map, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            var normalized = Normalizar(alias);
            if (map.TryGetValue(normalized, out var value))
            {
                return value;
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

        var clean = value.Replace(" ", string.Empty).Replace(".", string.Empty).Replace(",", ".");
        return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out number);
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

    private static void AgregarError(ImportExcelResultadoDto resultado, string mensaje)
    {
        if (resultado.Errores.Count < MaxErroresDetalle)
        {
            resultado.Errores.Add(mensaje);
        }
    }

    private static AnalisisCruceArchivo AnalizarArchivoParaCruce(IFormFile archivo)
    {
        using var stream = archivo.OpenReadStream();
        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidOperationException("El archivo no contiene hojas para procesar.");

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow == 0)
        {
            return new AnalisisCruceArchivo(archivo.FileName);
        }

        var headerRow = DetectarFilaEncabezado(worksheet, lastRow);
        var headerMap = ConstruirMapaEncabezados(worksheet, headerRow);

        var colServicio = BuscarColumna(headerMap,
            "numerosuministro", "suministro", "nis", "codigo suministro", "nro suministro",
            "nro servicio", "nro. servicio", "idnroservicio", "uunn_suministro", "servicio");

        var colReclamo = BuscarColumna(headerMap,
            "nroreclamo", "nro reclamo", "nro. reclamo", "reclamo");

        var colAtencion = BuscarColumna(headerMap,
            "nroatencion", "nro atencion", "nro. atencion", "atencion", "idatencionderivacionprimero", "idatencionderivacionultimo");

        var analisis = new AnalisisCruceArchivo(archivo.FileName)
        {
            EsquemaDetectado = DetectarEsquema(headerMap),
            ColumnasClaveDetectadas = new List<string>()
        };

        if (colServicio > 0) analisis.ColumnasClaveDetectadas.Add("Servicio");
        if (colReclamo > 0) analisis.ColumnasClaveDetectadas.Add("Reclamo");
        if (colAtencion > 0) analisis.ColumnasClaveDetectadas.Add("Atencion");

        for (var row = headerRow + 1; row <= lastRow; row++)
        {
            var servicio = colServicio > 0 ? NormalizarClaveCruce(LeerTexto(worksheet, row, colServicio)) : string.Empty;
            var reclamo = colReclamo > 0 ? NormalizarClaveCruce(LeerTexto(worksheet, row, colReclamo)) : string.Empty;
            var atencion = colAtencion > 0 ? NormalizarClaveCruce(LeerTexto(worksheet, row, colAtencion)) : string.Empty;

            if (string.IsNullOrWhiteSpace(servicio) && string.IsNullOrWhiteSpace(reclamo) && string.IsNullOrWhiteSpace(atencion))
            {
                continue;
            }

            analisis.FilasAnalizadas++;

            if (!string.IsNullOrWhiteSpace(servicio))
            {
                analisis.Servicios.Add(servicio);
            }

            if (!string.IsNullOrWhiteSpace(reclamo))
            {
                analisis.Reclamos.Add(reclamo);
            }

            if (!string.IsNullOrWhiteSpace(atencion))
            {
                analisis.Atenciones.Add(atencion);
            }
        }

        return analisis;
    }

    private static CruceExcelResultadoDto ConstruirCruce(AnalisisCruceArchivo archivoA, AnalisisCruceArchivo archivoB)
    {
        var coincidenciasServicio = archivoA.Servicios.Intersect(archivoB.Servicios).ToList();
        var coincidenciasReclamo = archivoA.Reclamos.Intersect(archivoB.Reclamos).ToList();
        var coincidenciasAtencion = archivoA.Atenciones.Intersect(archivoB.Atenciones).ToList();

        return new CruceExcelResultadoDto
        {
            Disponible = true,
            ArchivoA = archivoA.NombreArchivo,
            ArchivoB = archivoB.NombreArchivo,
            EsquemaArchivoA = archivoA.EsquemaDetectado,
            EsquemaArchivoB = archivoB.EsquemaDetectado,
            FilasAnalizadasArchivoA = archivoA.FilasAnalizadas,
            FilasAnalizadasArchivoB = archivoB.FilasAnalizadas,
            CoincidenciasServicio = coincidenciasServicio.Count,
            CoincidenciasReclamo = coincidenciasReclamo.Count,
            CoincidenciasAtencion = coincidenciasAtencion.Count,
            EjemplosServicioCoincidente = coincidenciasServicio.Take(5).ToList(),
            ColumnasClaveDetectadasArchivoA = archivoA.ColumnasClaveDetectadas,
            ColumnasClaveDetectadasArchivoB = archivoB.ColumnasClaveDetectadas
        };
    }

    private static string DetectarEsquema(Dictionary<string, int> headerMap)
    {
        var keys = headerMap.Keys.ToList();

        var tieneContraste = keys.Any(x => x.Contains("contraste") || x.Contains("lecturacontraste") || x.Contains("actacontraste"));
        var tieneOperativo = keys.Any(x => x.Contains("indicador") || x.Contains("diasatencion") || x.Contains("solucionacuerdo"));

        if (tieneContraste)
        {
            return "Reclamos-Contraste";
        }

        if (tieneOperativo)
        {
            return "Atenciones-Operativo";
        }

        return "General";
    }

    private static string NormalizarClaveCruce(string value)
    {
        return (value ?? string.Empty)
            .Trim()
            .ToUpperInvariant()
            .Replace(" ", string.Empty);
    }

    private static List<string> ObtenerColumnasMinimasFaltantes(int colSuministro, int colPeriodo, int colConsumo)
    {
        var faltantes = new List<string>();

        if (colSuministro == 0)
        {
            faltantes.Add("NumeroSuministro");
        }

        if (colPeriodo == 0)
        {
            faltantes.Add("Periodo");
        }

        if (colConsumo == 0)
        {
            faltantes.Add("ConsumoKwh");
        }

        return faltantes;
    }

    private sealed class AnalisisCruceArchivo
    {
        public AnalisisCruceArchivo(string nombreArchivo)
        {
            NombreArchivo = nombreArchivo;
        }

        public string NombreArchivo { get; }
        public string EsquemaDetectado { get; set; } = "General";
        public int FilasAnalizadas { get; set; }
        public HashSet<string> Servicios { get; } = new();
        public HashSet<string> Reclamos { get; } = new();
        public HashSet<string> Atenciones { get; } = new();
        public List<string> ColumnasClaveDetectadas { get; set; } = new();
    }

    private sealed class FilaTrabajoAnexo3
    {
        public string NumeroSuministro { get; set; } = string.Empty;
        public DateTime? Periodo { get; set; }
        public decimal? Consumo { get; set; }
        public List<XLCellValue> ValoresOriginales { get; set; } = new();
        public decimal? Promedio12Meses { get; set; }
        public decimal? Variacion { get; set; }
        public bool Excede40 { get; set; }
        public bool Tiene12Meses { get; set; }
        public bool PosibleLecturaCero { get; set; }
        public bool ErrorFacturacion { get; set; }
        public string Clasificacion { get; set; } = "NO CUMPLE CRITERIO";
    }
}
