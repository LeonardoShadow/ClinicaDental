using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class ServicioOdontologicoConfiguration : IEntityTypeConfiguration<ServicioOdontologico>
{
    public void Configure(EntityTypeBuilder<ServicioOdontologico> builder)
    {
        builder.ToTable("servicios_odontologicos", "operacion", tb =>
        {
            tb.HasTrigger("trg_servicios_odontologicos_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Codigo)
            .HasColumnName("codigo")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.Descripcion)
            .HasColumnName("descripcion");

        builder.Property(x => x.AreaAtencion)
            .HasColumnName("area_atencion")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.AreaAtencion)
            .IsRequired();

        builder.Property(x => x.DuracionMinutos)
            .HasColumnName("duracion_minutos")
            .IsRequired();

        builder.Property(x => x.PrecioReferencial)
            .HasColumnName("precio_referencial")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.RequiereConsentimiento)
            .HasColumnName("requiere_consentimiento")
            .IsRequired();

        builder.Property(x => x.VisiblePortal)
            .HasColumnName("visible_portal")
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
    }
}
