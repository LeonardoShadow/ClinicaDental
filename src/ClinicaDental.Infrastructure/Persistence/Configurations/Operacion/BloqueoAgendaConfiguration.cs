using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class BloqueoAgendaConfiguration : IEntityTypeConfiguration<BloqueoAgenda>
{
    public void Configure(EntityTypeBuilder<BloqueoAgenda> builder)
    {
        builder.ToTable("bloqueos_agenda", "operacion", tb =>
        {
            tb.HasTrigger("trg_bloqueos_agenda_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id");

        builder.Property(x => x.TipoBloqueo)
            .HasColumnName("tipo_bloqueo")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.TipoBloqueo)
            .IsRequired();

        builder.Property(x => x.FechaHoraInicio)
            .HasColumnName("fecha_hora_inicio")
            .IsRequired();

        builder.Property(x => x.FechaHoraFin)
            .HasColumnName("fecha_hora_fin")
            .IsRequired();

        builder.Property(x => x.Motivo)
            .HasColumnName("motivo")
            .HasMaxLength(250)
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

        builder.Property(x => x.UpdatedBy)
            .HasColumnName("updated_by");

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.HasOne(x => x.Profesional)
            .WithMany(p => p.BloqueosAgenda)
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
