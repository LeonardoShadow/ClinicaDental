using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class PacienteTutorConfiguration : IEntityTypeConfiguration<PacienteTutor>
{
    public void Configure(EntityTypeBuilder<PacienteTutor> builder)
    {
        builder.ToTable("paciente_tutores", "operacion", tb =>
        {
            tb.HasTrigger("trg_paciente_tutores_updated_at");
        });

        builder.HasKey(x => new { x.PacienteId, x.TutorId });

        builder.Property(x => x.PacienteId)
            .HasColumnName("paciente_id")
            .IsRequired();

        builder.Property(x => x.TutorId)
            .HasColumnName("tutor_id")
            .IsRequired();

        builder.Property(x => x.Parentesco)
            .HasColumnName("parentesco")
            .HasMaxLength(30)
            .HasConversion(DomainEnumConverters.ParentescoTutor)
            .IsRequired();

        builder.Property(x => x.EsPrincipal)
            .HasColumnName("es_principal")
            .IsRequired();

        builder.Property(x => x.AutorizadoReservas)
            .HasColumnName("autorizado_reservas")
            .IsRequired();

        builder.Property(x => x.AutorizadoConsentimiento)
            .HasColumnName("autorizado_consentimiento")
            .IsRequired();

        builder.Property(x => x.Activo)
            .HasColumnName("activo")
            .IsRequired();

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

        builder.HasOne(x => x.Paciente)
            .WithMany(p => p.PacienteTutores)
            .HasForeignKey(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Tutor)
            .WithMany(t => t.PacienteTutores)
            .HasForeignKey(x => x.TutorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
