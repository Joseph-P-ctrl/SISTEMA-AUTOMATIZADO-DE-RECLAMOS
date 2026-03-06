using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using SistemaReclamos.Models;

namespace SistemaReclamos.Services;

public class PdfResolucionService : IPdfResolucionService
{
    public Task<byte[]> GenerarResolucionAsync(Reclamo reclamo, EvaluacionReclamo evaluacion, CancellationToken cancellationToken = default)
    {
        var document = new PdfDocument();
        var page = document.AddPage();
        var graphics = XGraphics.FromPdfPage(page);

        var fontTitulo = new XFont("Verdana", 16, XFontStyle.Bold);
        var fontSubtitulo = new XFont("Verdana", 11, XFontStyle.Bold);
        var fontTexto = new XFont("Verdana", 10, XFontStyle.Regular);

        var y = 40;
        graphics.DrawString("Resolución automática de reclamo", fontTitulo, XBrushes.Black, new XRect(40, y, page.Width - 80, 30), XStringFormats.TopLeft);

        y += 40;
        graphics.DrawString("Datos del reclamo", fontSubtitulo, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);

        y += 25;
        graphics.DrawString($"Reclamo ID: {reclamo.Id}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Cliente: {reclamo.ClienteNombre}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Suministro: {reclamo.NumeroSuministro}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Periodo reclamado: {reclamo.PeriodoReclamado:yyyy-MM}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Consumo reclamado: {reclamo.ConsumoPeriodoReclamado:N2} kWh", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Tipo reclamo: {reclamo.TipoReclamo}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Resolutor: {reclamo.Resolutor ?? "No asignado"}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);

        y += 30;
        graphics.DrawString("Resultado de evaluación", fontSubtitulo, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);

        y += 25;
        graphics.DrawString($"Promedio últimos 12 periodos: {evaluacion.PromedioUltimos12Periodos:N2} kWh", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Variación porcentual: {evaluacion.VariacionPorcentual:N2}%", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Supera 40%: {(evaluacion.SuperaCuarentaPorciento ? "Sí" : "No")}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Lecturas en cero: {(evaluacion.TieneLecturasCero ? "Sí" : "No")}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Requiere contraste: {(evaluacion.RequiereContraste ? "Sí" : "No")}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Clasificación: {evaluacion.Resultado}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Monto refacturado: {reclamo.MontoRefacturado:N2}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 18;
        graphics.DrawString($"Observaciones: {evaluacion.Observaciones}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 40), XStringFormats.TopLeft);

        using var memoryStream = new MemoryStream();
        document.Save(memoryStream, false);
        return Task.FromResult(memoryStream.ToArray());
    }

    public Task<byte[]> GenerarCartaContrasteAsync(string numeroSuministro, string clienteNombre, string direccion, DateTime fechaHoraContraste, CancellationToken cancellationToken = default)
    {
        var document = new PdfDocument();
        var page = document.AddPage();
        var graphics = XGraphics.FromPdfPage(page);

        var fontTitulo = new XFont("Verdana", 14, XFontStyle.Bold);
        var fontTexto = new XFont("Verdana", 10, XFontStyle.Regular);

        var y = 40;
        graphics.DrawString("Carta de programación de contraste de medidor", fontTitulo, XBrushes.Black, new XRect(40, y, page.Width - 80, 30), XStringFormats.TopLeft);

        y += 45;
        graphics.DrawString($"Fecha de emisión: {DateTime.Now:dd/MM/yyyy}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 25;
        graphics.DrawString($"Señor(a): {clienteNombre}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 20;
        graphics.DrawString($"Suministro: {numeroSuministro}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 20;
        graphics.DrawString($"Dirección: {direccion}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 40), XStringFormats.TopLeft);
        y += 40;

        var mensaje = "Por medio de la presente, se comunica la programación de contraste del medidor asociado a su reclamo por consumo eléctrico.";
        graphics.DrawString(mensaje, fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 60), XStringFormats.TopLeft);

        y += 60;
        graphics.DrawString($"Fecha programada: {fechaHoraContraste:dd/MM/yyyy}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 20;
        graphics.DrawString($"Hora programada: {fechaHoraContraste:HH:mm}", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);

        y += 35;
        graphics.DrawString("Atentamente,", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);
        y += 20;
        graphics.DrawString("Sistema Automatizado de Reclamos - NGC", fontTexto, XBrushes.Black, new XRect(40, y, page.Width - 80, 20), XStringFormats.TopLeft);

        using var memoryStream = new MemoryStream();
        document.Save(memoryStream, false);
        return Task.FromResult(memoryStream.ToArray());
    }
}
