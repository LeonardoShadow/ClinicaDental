using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class ProfesionalServicioConfiguration : IEntityTypeConfiguration<ProfesionalServicio>
{
    public void Configure(EntityTypeBuilder<ProfesionalServicio> builder)
    {
        builder.ToTable("profesional_servicios", "operacion", tb =>
        {
            tb.HasTrigger("trg_profesional_servicios_updated_at");
        });

        builder.HasKey(x => new { x.ProfesionalId, x.ServicioId });

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.ServicioId)
            .HasColumnName("servicio_id")
            .IsRequired();

        builder.Property(x => x.PrecioPersonalizado)
            .HasColumnName("precio_personalizado")
            .HasPrecision(10, 2);

        builder.Property(x => x.Habilitado)
            .HasColumnName("habilitado")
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

        builder.HasOne(x => x.Profesional)
            .WithMany(p => p.ProfesionalServicios)
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Servicio)
            .WithMany(s => s.ProfesionalServicios)
            .HasForeignKey(x => x.ServicioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
