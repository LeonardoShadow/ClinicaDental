using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Seguridad;

internal sealed class PermisoConfiguration : IEntityTypeConfiguration<Permiso>
{
    public void Configure(EntityTypeBuilder<Permiso> builder)
    {
        builder.ToTable("permisos", "seguridad");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.Codigo)
            .HasColumnName("codigo")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.Modulo)
            .HasColumnName("modulo")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.ModuloPermiso)
            .IsRequired();

        builder.Property(x => x.Descripcion)
            .HasColumnName("descripcion")
            .HasMaxLength(200);

        builder.Property(x => x.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.HasIndex(x => x.Codigo)
            .IsUnique();
    }
}
