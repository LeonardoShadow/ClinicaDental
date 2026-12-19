using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class ProcedimientoClinicoConfiguration : IEntityTypeConfiguration<ProcedimientoClinico>
{
    public void Configure(EntityTypeBuilder<ProcedimientoClinico> builder)
    {
        builder.ToTable("procedimientos_clinicos", "clinico", tb =>
        {
            tb.HasTrigger("trg_procedimientos_clinicos_no_delete");
            tb.HasTrigger("trg_procedimientos_clinicos_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.PlanTratamientoId)
            .HasColumnName("plan_tratamiento_id")
            .IsRequired();

        builder.Property(x => x.AtencionId)
            .HasColumnName("atencion_id");

        builder.Property(x => x.ServicioId)
            .HasColumnName("servicio_id")
            .IsRequired();

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.PiezaDentalFdi)
            .HasColumnName("pieza_dental_fdi");

        builder.Property(x => x.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.EstadoProcedimiento)
            .IsRequired();

        builder.Property(x => x.NotasClinicas)
            .HasColumnName("notas_clinicas");

        builder.Property(x => x.FechaRealizacion)
            .HasColumnName("fecha_realizacion");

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

        builder.HasOne(x => x.PlanTratamiento)
            .WithMany(p => p.Procedimientos)
            .HasForeignKey(x => x.PlanTratamientoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Atencion)
            .WithMany(a => a.Procedimientos)
            .HasForeignKey(x => x.AtencionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Servicio)
            .WithMany()
            .HasForeignKey(x => x.ServicioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
