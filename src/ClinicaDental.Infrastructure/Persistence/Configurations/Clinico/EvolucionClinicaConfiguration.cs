using ClinicaDental.Domain.Entities.Clinico;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class EvolucionClinicaConfiguration : IEntityTypeConfiguration<EvolucionClinica>
{
    public void Configure(EntityTypeBuilder<EvolucionClinica> builder)
    {
        builder.ToTable("evoluciones_clinicas", "clinico", tb =>
        {
            tb.HasTrigger("trg_evoluciones_clinicas_no_delete");
            tb.HasTrigger("trg_evoluciones_clinicas_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ExpedienteId)
            .HasColumnName("expediente_id")
            .IsRequired();

        builder.Property(x => x.AtencionId)
            .HasColumnName("atencion_id");

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.FechaEvolucion)
            .HasColumnName("fecha_evolucion")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.NotaEvolucion)
            .HasColumnName("nota_evolucion")
            .IsRequired();

        builder.Property(x => x.Indicaciones)
            .HasColumnName("indicaciones");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by");

        builder.Property(x => x.UpdatedBy)
            .HasColumnName("updated_by");

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.HasOne(x => x.Expediente)
            .WithMany(e => e.Evoluciones)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Atencion)
            .WithMany(a => a.Evoluciones)
            .HasForeignKey(x => x.AtencionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
