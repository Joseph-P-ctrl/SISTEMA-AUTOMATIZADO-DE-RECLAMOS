namespace SistemaReclamos.DTOs;

public class ImportExcelResultadoDto
{
    public int RegistrosInsertados { get; set; }
    public int RegistrosOmitidos { get; set; }
    public List<string> Errores { get; set; } = new();
    public List<ImportExcelArchivoDetalleDto> Archivos { get; set; } = new();
    public CruceExcelResultadoDto? Cruce { get; set; }
}

public class ImportExcelArchivoDetalleDto
{
    public string NombreArchivo { get; set; } = string.Empty;
    public int RegistrosInsertados { get; set; }
    public int RegistrosOmitidos { get; set; }
    public List<string> Errores { get; set; } = new();
}

public class CruceExcelResultadoDto
{
    public bool Disponible { get; set; }
    public string ArchivoA { get; set; } = string.Empty;
    public string ArchivoB { get; set; } = string.Empty;
    public string EsquemaArchivoA { get; set; } = string.Empty;
    public string EsquemaArchivoB { get; set; } = string.Empty;
    public int FilasAnalizadasArchivoA { get; set; }
    public int FilasAnalizadasArchivoB { get; set; }
    public int CoincidenciasServicio { get; set; }
    public int CoincidenciasReclamo { get; set; }
    public int CoincidenciasAtencion { get; set; }
    public List<string> EjemplosServicioCoincidente { get; set; } = new();
    public List<string> ColumnasClaveDetectadasArchivoA { get; set; } = new();
    public List<string> ColumnasClaveDetectadasArchivoB { get; set; } = new();
}
