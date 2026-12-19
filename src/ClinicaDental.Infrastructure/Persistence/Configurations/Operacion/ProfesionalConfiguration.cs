using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class ProfesionalConfiguration : IEntityTypeConfiguration<Profesional>
{
    public void Configure(EntityTypeBuilder<Profesional> builder)
    {
        builder.ToTable("profesionales", "operacion", tb =>
        {
            tb.HasTrigger("trg_profesionales_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.EmpleadoId)
            .HasColumnName("empleado_id")
            .IsRequired();

        builder.Property(x => x.EspecialidadPrincipalId)
            .HasColumnName("especialidad_principal_id")
            .IsRequired();

        builder.Property(x => x.MatriculaProfesional)
            .HasColumnName("matricula_profesional")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Biografia)
            .HasColumnName("biografia");

        builder.Property(x => x.FotoUrl)
            .HasColumnName("foto_url")
            .HasMaxLength(500);

        builder.Property(x => x.ColorAgenda)
            .HasColumnName("color_agenda")
            .HasColumnType("character(7)")
            .HasMaxLength(7)
            .IsFixedLength();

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

        builder.HasOne(x => x.Empleado)
            .WithOne(e => e.Profesional)
            .HasForeignKey<Profesional>(x => x.EmpleadoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EspecialidadPrincipal)
            .WithMany(e => e.ProfesionalesPrincipales)
            .HasForeignKey(x => x.EspecialidadPrincipalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
