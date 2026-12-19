using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class ContenidoPortalConfiguration : IEntityTypeConfiguration<ContenidoPortal>
{
    public void Configure(EntityTypeBuilder<ContenidoPortal> builder)
    {
        builder.ToTable("contenido_portal", "operacion", tb =>
        {
            tb.HasTrigger("trg_contenido_portal_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Clave)
            .HasColumnName("clave")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(x => x.Titulo)
            .HasColumnName("titulo")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Contenido)
            .HasColumnName("contenido")
            .IsRequired();

        builder.Property(x => x.Orden)
            .HasColumnName("orden")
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

        builder.Property(x => x.UpdatedBy)
            .HasColumnName("updated_by");

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");
    }
}
