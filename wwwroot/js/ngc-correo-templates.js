(function () {
  function buildCorreoContraste(contraste) {
    return [
      'Estimado usuario:',
      '',
      `Se le comunica que se realizara el contraste del medidor del suministro ${contraste.suministro}.`,
      '',
      `Fecha: ${contraste.fecha}`,
      `Hora: ${contraste.hora}`,
      '',
      'Atentamente,',
      'Area de Gestion de Reclamos'
    ].join('\n');
  }

  function buildCorreosContraste(contrastes) {
    return (Array.isArray(contrastes) ? contrastes : []).map(buildCorreoContraste);
  }

  function sanitizeFilePart(value) {
    return String(value || 'carta')
      .replace(/[^a-zA-Z0-9_-]/g, '_')
      .replace(/_+/g, '_')
      .replace(/^_+|_+$/g, '');
  }

  function descargarCartaTxt(contenido, suministro) {
    const text = String(contenido || '').trim();
    if (!text) return;

    const blob = new Blob([text], { type: 'text/plain;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    const stamp = new Date().toISOString().slice(0, 10);
    const safeSuministro = sanitizeFilePart(suministro || 'sin_suministro');

    a.href = url;
    a.download = `carta_contraste_${safeSuministro}_${stamp}.txt`;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  }

  window.NgcCorreoTemplates = {
    buildCorreoContraste,
    buildCorreosContraste,
    descargarCartaTxt
  };
})();
