using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class CitaEstadoHistorialConfiguration : IEntityTypeConfiguration<CitaEstadoHistorial>
{
    public void Configure(EntityTypeBuilder<CitaEstadoHistorial> builder)
    {
        builder.ToTable("cita_estado_historial", "operacion");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CitaId)
            .HasColumnName("cita_id")
            .IsRequired();

        builder.Property(x => x.EstadoAnterior)
            .HasColumnName("estado_anterior")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.EstadoCita);

        builder.Property(x => x.EstadoNuevo)
            .HasColumnName("estado_nuevo")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.EstadoCita)
            .IsRequired();

        builder.Property(x => x.Observacion)
            .HasColumnName("observacion")
            .HasMaxLength(300);

        builder.Property(x => x.CambiadoPor)
            .HasColumnName("cambiado_por");

        builder.Property(x => x.CambiadoEn)
            .HasColumnName("cambiado_en")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.HasOne(x => x.Cita)
            .WithMany(c => c.HistorialEstados)
            .HasForeignKey(x => x.CitaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
