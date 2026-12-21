using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class PlanTratamientoConfiguration : IEntityTypeConfiguration<PlanTratamiento>
{
    public void Configure(EntityTypeBuilder<PlanTratamiento> builder)
    {
        builder.ToTable("planes_tratamiento", "clinico", tb =>
        {
            tb.HasTrigger("trg_planes_tratamiento_no_delete");
            tb.HasTrigger("trg_planes_tratamiento_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ExpedienteId)
            .HasColumnName("expediente_id")
            .IsRequired();

        builder.Property(x => x.AtencionOrigenId)
            .HasColumnName("atencion_origen_id");

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.Titulo)
            .HasColumnName("titulo")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Descripcion)
            .HasColumnName("descripcion");

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.EstadoPlanTratamiento)
            .IsRequired();

        builder.Property(x => x.FechaInicio)
            .HasColumnName("fecha_inicio")
            .HasDefaultValueSql("CURRENT_DATE")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.FechaFinEstimada)
            .HasColumnName("fecha_fin_estimada");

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
            .WithMany(e => e.PlanesTratamiento)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AtencionOrigen)
            .WithMany()
            .HasForeignKey(x => x.AtencionOrigenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
