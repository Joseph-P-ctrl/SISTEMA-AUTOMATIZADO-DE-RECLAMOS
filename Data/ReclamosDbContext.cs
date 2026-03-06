using Microsoft.EntityFrameworkCore;
using SistemaReclamos.Models;

namespace SistemaReclamos.Data;

public class ReclamosDbContext : DbContext
{
    public ReclamosDbContext(DbContextOptions<ReclamosDbContext> options) : base(options)
    {
    }

    public DbSet<Reclamo> Reclamos => Set<Reclamo>();
    public DbSet<HistoricoConsumo> HistoricosConsumo => Set<HistoricoConsumo>();
    public DbSet<EvaluacionReclamo> EvaluacionesReclamo => Set<EvaluacionReclamo>();
    public DbSet<OrdenTrabajo> OrdenesTrabajo => Set<OrdenTrabajo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Reclamo>()
            .HasIndex(x => x.NumeroSuministro);

        modelBuilder.Entity<HistoricoConsumo>()
            .HasIndex(x => new { x.NumeroSuministro, x.Periodo });

        modelBuilder.Entity<EvaluacionReclamo>()
            .HasOne(x => x.Reclamo)
            .WithOne(x => x.Evaluacion)
            .HasForeignKey<EvaluacionReclamo>(x => x.ReclamoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrdenTrabajo>()
            .HasOne(x => x.Reclamo)
            .WithMany(x => x.OrdenesTrabajo)
            .HasForeignKey(x => x.ReclamoId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Reclamo>()
            .Property(x => x.ConsumoPeriodoReclamado)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Reclamo>()
            .Property(x => x.MontoRefacturado)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HistoricoConsumo>()
            .Property(x => x.ConsumoKwh)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HistoricoConsumo>()
            .Property(x => x.Lectura)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HistoricoConsumo>()
            .Property(x => x.LecturaInicial)
            .HasPrecision(18, 2);

        modelBuilder.Entity<HistoricoConsumo>()
            .Property(x => x.LecturaFinal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<EvaluacionReclamo>()
            .Property(x => x.PromedioUltimos12Periodos)
            .HasPrecision(18, 2);

        modelBuilder.Entity<EvaluacionReclamo>()
            .Property(x => x.ConsumoPeriodoReclamado)
            .HasPrecision(18, 2);

        modelBuilder.Entity<EvaluacionReclamo>()
            .Property(x => x.VariacionPorcentual)
            .HasPrecision(9, 2);

        modelBuilder.Entity<EvaluacionReclamo>()
            .Property(x => x.PromedioCalculado)
            .HasPrecision(18, 2);

        modelBuilder.Entity<OrdenTrabajo>()
            .Property(x => x.LecturaTomada)
            .HasPrecision(18, 2);
    }
}
