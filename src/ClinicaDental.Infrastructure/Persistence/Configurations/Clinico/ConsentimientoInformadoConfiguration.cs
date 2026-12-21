using ClinicaDental.Domain.Entities.Clinico;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class ConsentimientoInformadoConfiguration : IEntityTypeConfiguration<ConsentimientoInformado>
{
    public void Configure(EntityTypeBuilder<ConsentimientoInformado> builder)
    {
        builder.ToTable("consentimientos_informados", "clinico", tb =>
        {
            tb.HasTrigger("trg_consentimientos_informados_no_delete");
            tb.HasTrigger("trg_consentimientos_informados_updated_at");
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

        builder.Property(x => x.TutorId)
            .HasColumnName("tutor_id");

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.TipoProcedimiento)
            .HasColumnName("tipo_procedimiento")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.DetalleAutorizacion)
            .HasColumnName("detalle_autorizacion")
            .IsRequired();

        builder.Property(x => x.Autorizado)
            .HasColumnName("autorizado")
            .IsRequired();

        builder.Property(x => x.FechaAutorizacion)
            .HasColumnName("fecha_autorizacion")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.RevocadoEn)
            .HasColumnName("revocado_en");

        builder.Property(x => x.MotivoRevocacion)
            .HasColumnName("motivo_revocacion")
            .HasMaxLength(300);

        builder.Property(x => x.Observaciones)
            .HasColumnName("observaciones")
            .HasMaxLength(300);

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
            .WithMany(e => e.Consentimientos)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Cita)
            .WithMany()
            .HasForeignKey(x => x.CitaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Tutor)
            .WithMany()
            .HasForeignKey(x => x.TutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
