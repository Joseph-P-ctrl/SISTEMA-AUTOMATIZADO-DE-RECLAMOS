using Microsoft.EntityFrameworkCore;
using SistemaReclamos.Data;
using SistemaReclamos.RulesEngine;
using SistemaReclamos.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("ReclamosConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'ReclamosConnection'.");

builder.Services.AddDbContext<ReclamosDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IReglasReclamoService, ReglasReclamoService>();
builder.Services.AddScoped<IProcesamientoReclamoService, ProcesamientoReclamoService>();
builder.Services.AddScoped<IExcelImportService, ExcelImportService>();
builder.Services.AddScoped<IPdfResolucionService, PdfResolucionService>();
builder.Services.AddScoped<IFlujoNgcService, FlujoNgcService>();
builder.Services.AddScoped<INgcDataExtractionService, NgcDataExtractionService>();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            mensaje = "Ocurrió un error inesperado durante el procesamiento."
        });
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run();
