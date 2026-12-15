using Lumina.Redenciones;
using Lumina.Puntos.Datos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lumina.Redenciones.Datos;

internal sealed class PremioCentroConfiguracion : IEntityTypeConfiguration<PremioCentroEntidad>
{
    public void Configure(EntityTypeBuilder<PremioCentroEntidad> b)
    {
        b.ToTable("premio_centro", t =>
        {
            // Segunda línea de defensa contra vender la misma unidad dos veces.
            t.HasCheckConstraint("ck_premio_centro_existencias", "existencias >= 0");
            t.HasCheckConstraint("ck_premio_centro_puntos_unidad", "puntos_unidad > 0");
        });
        b.HasKey(p => new { p.Campana, p.Centro, p.Premio });
        b.Property(p => p.Campana).HasMaxLength(16);
        b.Property(p => p.Centro).HasMaxLength(16);
        b.Property(p => p.Premio).HasMaxLength(16);
        b.Property(p => p.Descripcion).HasMaxLength(120);
        b.HasOne<CampanaEntidad>().WithMany().HasForeignKey(p => p.Campana).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RedencionConfiguracion : IEntityTypeConfiguration<RedencionEntidad>
{

    public void Configure(EntityTypeBuilder<RedencionEntidad> b)
    {
        b.ToTable("redencion", t =>
        {
            t.HasCheckConstraint("ck_redencion_cantidad", "cantidad > 0");
            t.HasCheckConstraint("ck_redencion_puntos", "puntos > 0");
            t.HasCheckConstraint("ck_redencion_saldo", "saldo_disponible >= 0");
            t.HasCheckConstraint("ck_redencion_canal", "canal IN ('CENTRO', 'LINEA_TELEFONICA')");
        });
        b.HasKey(r => r.Id);
        b.Property(r => r.Id)
            .HasMaxLength(16)
            .ValueGeneratedOnAdd()
            .HasDefaultValueSql($"'RD-' || lpad(nextval('{RedencionesModulo.SecuenciaRedencion}')::text, 6, '0')");
        b.Property(r => r.Asesora).HasMaxLength(16);
        b.Property(r => r.Centro).HasMaxLength(16);
        b.Property(r => r.Canal).HasMaxLength(20);
        b.Property(r => r.Premio).HasMaxLength(16);
        b.HasOne<AsesoraEntidad>().WithMany().HasForeignKey(r => r.Asesora).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(r => r.Consumos).WithOne().HasForeignKey(c => c.RedencionId).OnDelete(DeleteBehavior.Restrict);
        // "Redenciones recientes" del GET: las 10 últimas de la asesora.
        b.HasIndex(r => new { r.Asesora, r.FechaHora }).IsDescending(false, true);
    }
}

internal sealed class ConsumoConfiguracion : IEntityTypeConfiguration<ConsumoEntidad>
{
    public void Configure(EntityTypeBuilder<ConsumoEntidad> b)
    {
        b.ToTable("consumo", t => t.HasCheckConstraint("ck_consumo_puntos", "puntos > 0"));
        b.HasKey(c => new { c.RedencionId, c.Lote });
        b.Property(c => c.RedencionId).HasMaxLength(16);
        b.Property(c => c.Lote).HasMaxLength(16);
        b.HasOne<LoteEntidad>().WithMany().HasForeignKey(c => c.Lote).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class IdempotenciaConfiguracion : IEntityTypeConfiguration<IdempotenciaEntidad>
{
    public void Configure(EntityTypeBuilder<IdempotenciaEntidad> b)
    {
        // La PK (asesora, clave) es el candado de la clave: un INSERT ... ON CONFLICT concurrente espera al primero.
        b.ToTable("idempotencia");
        b.HasKey(i => new { i.Asesora, i.Clave });
        b.Property(i => i.Asesora).HasMaxLength(16);
        b.Property(i => i.HashCuerpo).HasMaxLength(64);
        // text y no jsonb: jsonb normaliza (reordena claves, cambia espacios) y el reenvío debe devolver la respuesta byte a byte.
        b.Property(i => i.RespuestaJson).HasColumnType("text");
    }
}

