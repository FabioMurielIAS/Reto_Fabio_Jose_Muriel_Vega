using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lumina.Puntos.Datos;

internal sealed class CampanaConfiguracion : IEntityTypeConfiguration<CampanaEntidad>
{
    public void Configure(EntityTypeBuilder<CampanaEntidad> b)
    {
        b.ToTable("campana", t => t.HasCheckConstraint("ck_campana_intervalo", "cierre > inicio"));
        b.HasKey(c => c.Codigo);
        b.Property(c => c.Codigo).HasMaxLength(16);
        b.HasIndex(c => c.Orden).IsUnique();
    }
}

internal sealed class AsesoraConfiguracion : IEntityTypeConfiguration<AsesoraEntidad>
{
    public void Configure(EntityTypeBuilder<AsesoraEntidad> b)
    {
        // La fila de la asesora es también el candado por asesora del POST (SELECT ... FOR UPDATE).
        b.ToTable("asesora");
        b.HasKey(a => a.Codigo);
        b.Property(a => a.Codigo).HasMaxLength(16);
        b.Property(a => a.Centro).HasMaxLength(16);
        b.Property(a => a.UltimaCampanaFacturada).HasMaxLength(16);
        b.HasOne<CampanaEntidad>().WithMany().HasForeignKey(a => a.UltimaCampanaFacturada).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LoteConfiguracion : IEntityTypeConfiguration<LoteEntidad>
{
    public void Configure(EntityTypeBuilder<LoteEntidad> b)
    {
        b.ToTable("lote", t =>
        {
            t.HasCheckConstraint("ck_lote_puntos_positivos", "puntos > 0");
            // Defensa en la base: ningún error de código puede dejar un lote negativo o con más de lo abonado.
            t.HasCheckConstraint("ck_lote_restante_en_rango", "restante >= 0 AND restante <= puntos");
        });
        b.HasKey(l => l.Codigo);
        b.Property(l => l.Codigo).HasMaxLength(16);
        b.Property(l => l.Asesora).HasMaxLength(16);
        b.Property(l => l.CampanaOrigen).HasMaxLength(16);
        b.HasOne<AsesoraEntidad>().WithMany().HasForeignKey(l => l.Asesora).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CampanaEntidad>().WithMany().HasForeignKey(l => l.CampanaOrigen).OnDelete(DeleteBehavior.Restrict);
        // El GET lee "lotes de la asesora con restante > 0 y vence >= ahora": índice por (asesora, vence).
        b.HasIndex(l => new { l.Asesora, l.Vence });
    }
}
