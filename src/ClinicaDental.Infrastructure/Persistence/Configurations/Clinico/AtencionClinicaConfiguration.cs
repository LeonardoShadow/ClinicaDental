using ClinicaDental.Domain.Entities.Clinico;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class AtencionClinicaConfiguration : IEntityTypeConfiguration<AtencionClinica>
{
    public void Configure(EntityTypeBuilder<AtencionClinica> builder)
    {
        builder.ToTable("atenciones_clinicas", "clinico", tb =>
        {
            tb.HasTrigger("trg_atenciones_clinicas_no_delete");
            tb.HasTrigger("trg_atenciones_clinicas_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ExpedienteId)
            .HasColumnName("expediente_id")
            .IsRequired();

        builder.Property(x => x.CitaId)
            .HasColumnName("cita_id");

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.FechaAtencion)
            .HasColumnName("fecha_atencion")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.MotivoConsulta)
            .HasColumnName("motivo_consulta")
            .IsRequired();

        builder.Property(x => x.EvaluacionClinica)
            .HasColumnName("evaluacion_clinica")
            .IsRequired();

        builder.Property(x => x.EvolucionObservaciones)
            .HasColumnName("evolucion_observaciones");

        builder.Property(x => x.IndicacionesPaciente)
            .HasColumnName("indicaciones_paciente");

        builder.Property(x => x.FechaProximaCitaSugerida)
            .HasColumnName("fecha_proxima_cita_sugerida");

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
            .WithMany(e => e.Atenciones)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Cita)
            .WithMany()
            .HasForeignKey(x => x.CitaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
