(function () {
  function mapAnalisisRows(analisis) {
    return (Array.isArray(analisis) ? analisis : []).map((row) => ({
      Suministro: row.suministro || '',
      ConsumoActual: Number(row.consumoActual || 0),
      FuenteConsumo: row.consumoFuente || '',
      PromedioHistorico: Number(row.promedio || 0),
      FuentePromedio: row.promedioFuente || '',
      Resultado: row.resultado || '',
      Accion: row.accion || ''
    }));
  }

  function mapContrasteRows(contrastes) {
    return (Array.isArray(contrastes) ? contrastes : []).map((row) => ({
      Suministro: row.suministro || '',
      Fecha: row.fecha || '',
      Hora: row.hora || '',
      Trabajo: row.trabajo || ''
    }));
  }

  function mapCartaRows(cartas, contrastes) {
    const cartasList = Array.isArray(cartas) ? cartas : [];
    const contrastesList = Array.isArray(contrastes) ? contrastes : [];

    return cartasList.map((carta, index) => ({
      Carta: `Carta ${index + 1}`,
      Suministro: contrastesList[index]?.suministro || '',
      Contenido: String(carta || '')
    }));
  }

  function toSheet(rows, emptyColumns) {
    if (rows.length > 0) {
      return XLSX.utils.json_to_sheet(rows);
    }

    const fallbackRow = Object.fromEntries((emptyColumns || []).map((c) => [c, '']));
    return XLSX.utils.json_to_sheet([fallbackRow]);
  }

  function toCsv(rows, columns) {
    const header = columns;
    const body = rows.map((r) => columns.map((c) => r[c] ?? ''));
    return [header, ...body]
      .map((cols) => cols.map((v) => `"${String(v).replace(/"/g, '""')}"`).join(','))
      .join('\n');
  }

  function downloadTextFile(content, fileName, mimeType) {
    const blob = new Blob([content], { type: mimeType || 'text/plain;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  }

  function exportarExcelNcg(resultado) {
    const source = resultado || {};
    const analisisRows = mapAnalisisRows(source.analisis);
    const contrasteRows = mapContrasteRows(source.contrastes);
    const cartasRows = mapCartaRows(source.cartas, source.contrastes);

    const stamp = new Date().toISOString().slice(0, 10);
    if (typeof window.XLSX === 'undefined') {
      const analisisCols = ['Suministro', 'ConsumoActual', 'FuenteConsumo', 'PromedioHistorico', 'FuentePromedio', 'Resultado', 'Accion'];
      const contrasteCols = ['Suministro', 'Fecha', 'Hora', 'Trabajo'];
      const cartaCols = ['Carta', 'Suministro', 'Contenido'];

      const csvCompleto = [
        '[Analisis]',
        toCsv(analisisRows, analisisCols),
        '',
        '[Contrastes]',
        toCsv(contrasteRows, contrasteCols),
        '',
        '[Cartas]',
        toCsv(cartasRows, cartaCols)
      ].join('\n');

      downloadTextFile(csvCompleto, `ngc_reclamos_completo_${stamp}.csv`, 'text/csv;charset=utf-8;');
      return;
    }

    const wb = XLSX.utils.book_new();
    const wsAnalisis = toSheet(analisisRows, ['Suministro', 'ConsumoActual', 'FuenteConsumo', 'PromedioHistorico', 'FuentePromedio', 'Resultado', 'Accion']);
    const wsContrastes = toSheet(contrasteRows, ['Suministro', 'Fecha', 'Hora', 'Trabajo']);
    const wsCartas = toSheet(cartasRows, ['Carta', 'Suministro', 'Contenido']);

    XLSX.utils.book_append_sheet(wb, wsAnalisis, 'Analisis');
    XLSX.utils.book_append_sheet(wb, wsContrastes, 'Contrastes');
    XLSX.utils.book_append_sheet(wb, wsCartas, 'Cartas');

    XLSX.writeFile(wb, `ngc_reclamos_completo_${stamp}.xlsx`);
  }

  window.NgcExportService = {
    exportarExcelNcg
  };
})();
