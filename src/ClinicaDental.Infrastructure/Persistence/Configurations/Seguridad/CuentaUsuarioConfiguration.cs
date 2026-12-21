using ClinicaDental.Domain.Entities.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Seguridad;

internal sealed class CuentaUsuarioConfiguration : IEntityTypeConfiguration<CuentaUsuario>
{
    public void Configure(EntityTypeBuilder<CuentaUsuario> builder)
    {
        builder.ToTable("cuentas_usuario", "seguridad", tb =>
        {
            tb.HasTrigger("trg_cuentas_usuario_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Email)
            .HasColumnName("email")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.NombreMostrar)
            .HasColumnName("nombre_mostrar")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.Telefono)
            .HasColumnName("telefono")
            .HasMaxLength(30);

        builder.Property(x => x.IdiomaPreferido)
            .HasColumnName("idioma_preferido")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.EmailVerificado)
            .HasColumnName("email_verificado")
            .IsRequired();

        builder.Property(x => x.DebeCambiarPassword)
            .HasColumnName("debe_cambiar_password")
            .IsRequired();

        builder.Property(x => x.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(x => x.IntentosFallidos)
            .HasColumnName("intentos_fallidos")
            .IsRequired();

        builder.Property(x => x.BloqueadoHasta)
            .HasColumnName("bloqueado_hasta");

        builder.Property(x => x.UltimoAccesoEn)
            .HasColumnName("ultimo_acceso_en");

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
