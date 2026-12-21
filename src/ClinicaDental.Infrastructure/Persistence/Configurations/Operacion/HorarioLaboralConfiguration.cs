using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class HorarioLaboralConfiguration : IEntityTypeConfiguration<HorarioLaboral>
{
    public void Configure(EntityTypeBuilder<HorarioLaboral> builder)
    {
        builder.ToTable("horarios_laborales", "operacion", tb =>
        {
            tb.HasTrigger("trg_horarios_laborales_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.DiaSemana)
            .HasColumnName("dia_semana")
            .IsRequired();

        builder.Property(x => x.HoraInicio)
            .HasColumnName("hora_inicio")
            .IsRequired();

        builder.Property(x => x.HoraFin)
            .HasColumnName("hora_fin")
            .IsRequired();

        builder.Property(x => x.VigenteDesde)
            .HasColumnName("vigente_desde")
            .HasDefaultValueSql("CURRENT_DATE")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.VigenteHasta)
            .HasColumnName("vigente_hasta");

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
            .WithMany(p => p.HorariosLaborales)
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
