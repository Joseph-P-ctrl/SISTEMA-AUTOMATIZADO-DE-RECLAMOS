using Microsoft.AspNetCore.Http;

namespace SistemaReclamos.DTOs;

public class CargarExcelRequestDto
{
    public IFormFile? Archivo { get; set; }
    public List<IFormFile>? Archivos { get; set; }

    public IReadOnlyList<IFormFile> ObtenerArchivos()
    {
        var resultado = new List<IFormFile>();

        if (Archivos is not null)
        {
            resultado.AddRange(Archivos.Where(x => x is not null));
        }

        if (Archivo is not null)
        {
            resultado.Add(Archivo);
        }

        return resultado;
    }
}
