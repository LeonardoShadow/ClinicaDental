using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class ProfesionalEspecialidadConfiguration : IEntityTypeConfiguration<ProfesionalEspecialidad>
{
    public void Configure(EntityTypeBuilder<ProfesionalEspecialidad> builder)
    {
        builder.ToTable("profesional_especialidades", "operacion");

        builder.HasKey(x => new { x.ProfesionalId, x.EspecialidadId });

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.EspecialidadId)
            .HasColumnName("especialidad_id")
            .IsRequired();

        builder.Property(x => x.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by");

        builder.HasOne(x => x.Profesional)
            .WithMany(p => p.EspecialidadesSecundarias)
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Especialidad)
            .WithMany(e => e.ProfesionalEspecialidades)
            .HasForeignKey(x => x.EspecialidadId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
