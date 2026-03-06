namespace SistemaReclamos.DTOs;

public class NgcLoginRequestDto
{
    public string Usuario { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
    public string? Servidor { get; set; }
    public string? BaseDatos { get; set; }
    public int LimitePorGrupo { get; set; } = 1000;
}

public class NgcExtraccionResultadoDto
{
    public string Servidor { get; set; } = string.Empty;
    public string BaseDatos { get; set; } = string.Empty;
    public string TablaDetectada { get; set; } = string.Empty;
    public string ColumnaEstado { get; set; } = string.Empty;
    public int TotalLeidos { get; set; }
    public int TotalNoLeidos { get; set; }
    public List<Dictionary<string, object?>> Leidos { get; set; } = new();
    public List<Dictionary<string, object?>> NoLeidos { get; set; } = new();
    public List<string> Advertencias { get; set; } = new();
}
