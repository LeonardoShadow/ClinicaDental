using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class EmpleadoConfiguration : IEntityTypeConfiguration<Empleado>
{
    public void Configure(EntityTypeBuilder<Empleado> builder)
    {
        builder.ToTable("empleados", "operacion", tb =>
        {
            tb.HasTrigger("trg_empleados_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(x => x.Nombres)
            .HasColumnName("nombres")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.Apellidos)
            .HasColumnName("apellidos")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.DocumentoIdentidad)
            .HasColumnName("documento_identidad")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Cargo)
            .HasColumnName("cargo")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(x => x.Telefono)
            .HasColumnName("telefono")
            .HasMaxLength(30);

        builder.Property(x => x.Direccion)
            .HasColumnName("direccion")
            .HasMaxLength(250);

        builder.Property(x => x.FechaIngreso)
            .HasColumnName("fecha_ingreso")
            .HasDefaultValueSql("CURRENT_DATE")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.FechaBaja)
            .HasColumnName("fecha_baja");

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

        builder.Ignore(x => x.NombreCompleto);

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
