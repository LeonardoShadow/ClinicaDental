using ClinicaDental.Domain.Entities.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Seguridad;

internal sealed class UsuarioRolConfiguration : IEntityTypeConfiguration<UsuarioRol>
{
    public void Configure(EntityTypeBuilder<UsuarioRol> builder)
    {
        builder.ToTable("usuario_roles", "seguridad");

        builder.HasKey(x => new { x.UsuarioId, x.RolId });

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(x => x.RolId)
            .HasColumnName("rol_id")
            .IsRequired();

        builder.Property(x => x.AsignadoEn)
            .HasColumnName("asignado_en")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.AsignadoPor)
            .HasColumnName("asignado_por");

        builder.HasOne(x => x.Usuario)
            .WithMany(u => u.UsuarioRoles)
            .HasForeignKey(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Rol)
            .WithMany(r => r.UsuarioRoles)
            .HasForeignKey(x => x.RolId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AsignadoPorUsuario)
            .WithMany()
            .HasForeignKey(x => x.AsignadoPor)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
