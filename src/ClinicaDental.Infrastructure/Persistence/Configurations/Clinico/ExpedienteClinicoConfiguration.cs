using ClinicaDental.Domain.Entities.Clinico;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class ExpedienteClinicoConfiguration : IEntityTypeConfiguration<ExpedienteClinico>
{
    public void Configure(EntityTypeBuilder<ExpedienteClinico> builder)
    {
        builder.ToTable("expedientes_clinicos", "clinico", tb =>
        {
            tb.HasTrigger("trg_expedientes_clinicos_no_delete");
            tb.HasTrigger("trg_expedientes_clinicos_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.PacienteId)
            .HasColumnName("paciente_id")
            .IsRequired();

        builder.Property(x => x.NumeroExpediente)
            .HasColumnName("numero_expediente")
            .HasMaxLength(30)
            .HasDefaultValueSql("('HC-'::text || upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.GrupoSanguineo)
            .HasColumnName("grupo_sanguineo")
            .HasMaxLength(5);

        builder.Property(x => x.AntecedentesMedicos)
            .HasColumnName("antecedentes_medicos");

        builder.Property(x => x.Alergias)
            .HasColumnName("alergias");

        builder.Property(x => x.MedicamentosActuales)
            .HasColumnName("medicamentos_actuales");

        builder.Property(x => x.AntecedentesOdontologicos)
            .HasColumnName("antecedentes_odontologicos");

        builder.Property(x => x.ObservacionesGenerales)
            .HasColumnName("observaciones_generales");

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

        builder.HasOne(x => x.Paciente)
            .WithMany()
            .HasForeignKey(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
