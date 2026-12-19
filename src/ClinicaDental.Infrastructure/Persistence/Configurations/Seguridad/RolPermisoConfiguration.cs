using ClinicaDental.Domain.Entities.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Seguridad;

internal sealed class RolPermisoConfiguration : IEntityTypeConfiguration<RolPermiso>
{
    public void Configure(EntityTypeBuilder<RolPermiso> builder)
    {
        builder.ToTable("rol_permisos", "seguridad", tb =>
        {
            tb.HasTrigger("trg_rol_permisos_sin_clinico_admin");
        });

        builder.HasKey(x => new { x.RolId, x.PermisoId });

        builder.Property(x => x.RolId)
            .HasColumnName("rol_id")
            .IsRequired();

        builder.Property(x => x.PermisoId)
            .HasColumnName("permiso_id")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.HasOne(x => x.Rol)
            .WithMany(r => r.RolPermisos)
            .HasForeignKey(x => x.RolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Permiso)
            .WithMany(p => p.RolPermisos)
            .HasForeignKey(x => x.PermisoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
