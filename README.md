# SistemaReclamos (.NET 8 Web API)

API para automatizar la gestión de reclamos por exceso de consumo.

## Requisitos

- .NET SDK 8
- SQL Server (cadena configurable en `appsettings.json`)

## Configuración

1. Edita la cadena de conexión en `appsettings.json`:
   - `ConnectionStrings:ReclamosConnection` (principal)
   - `ConnectionStrings:ServidorNGC` (alternativa/fallback)
2. Herramienta EF local ya configurada con `dotnet-ef` (manifiesto en `dotnet-tools.json`).
3. Crear base de datos:
   - Opción A (automática): `dotnet ef database update`
   - Opción B (manual): ejecutar el script `DatabaseScripts/InitialCreate.sql` en SQL Server Management Studio.

## Ejecutar en VS Code

```bash
dotnet restore
dotnet run
```

Swagger:
- `https://localhost:xxxx/swagger`

## Prueba completa en un comando

Desde la carpeta raíz del proyecto ejecuta:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\probar-flujo.ps1
```

El script ejecuta automáticamente:
- Levantar API (si no está activa)
- Cargar Excel de ejemplo
- Registrar reclamo
- Evaluar reclamo
- Consultar resultado con PDF

## Endpoints principales

- `POST /api/reclamos/cargar-excel`
  - Form-data: `archivo` (Excel)
  - Columnas esperadas (orden):
    1. NumeroSuministro
    2. Periodo
    3. ConsumoKwh
    4. LecturaInicial
    5. LecturaFinal
      6. TipoLectura (opcional)
      7. MedidorTipo (opcional: Interior/Fachada/Poste)
      8. CambioMedidor (opcional: true/false)
   - Archivo de ejemplo listo para usar: `Samples/HistoricoConsumo_Ejemplo.xlsx`
- `POST /api/reclamos/registrar`
- `POST /api/reclamos/analizar-anexo3`
   - Form-data: `archivo` (Excel)
   - Crea una copia de trabajo del Excel en `Samples/AnalisisAnexo3`
   - Limpia filas vacías/totales, ordena por suministro y periodo, agrega columnas de análisis técnico (Anexo 3) y clasificación automática
- `POST /api/reclamos/{id}/evaluar`
- `GET /api/reclamos/{id}/resultado?incluirPdf=true|false`
- `GET /api/reclamos/metricas`

`POST /api/reclamos/registrar` admite además:
- `tipoReclamo`: `ExcesoConsumo`, `AlumbradoPublico`, `Denuncia`, `Otro`
- `resolutor`: nombre del analista/responsable

## Estructura

- `Controllers`
- `Models`
- `Data`
- `Services`
- `RulesEngine`
- `DTOs`
