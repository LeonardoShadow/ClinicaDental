using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class PacienteConfiguration : IEntityTypeConfiguration<Paciente>
{
    public void Configure(EntityTypeBuilder<Paciente> builder)
    {
        builder.ToTable("pacientes", "operacion", tb =>
        {
            tb.HasTrigger("trg_pacientes_updated_at");
            tb.HasTrigger("trg_pacientes_validar_fecha_nac");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id");

        builder.Property(x => x.CodigoPaciente)
            .HasColumnName("codigo_paciente")
            .HasMaxLength(30)
            .HasDefaultValueSql("('PAC-'::text || upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd()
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
            .HasMaxLength(30);

        builder.Property(x => x.FechaNacimiento)
            .HasColumnName("fecha_nacimiento")
            .IsRequired();

        builder.Property(x => x.Sexo)
            .HasColumnName("sexo")
            .HasMaxLength(15)
            .HasConversion(DomainEnumConverters.SexoPaciente);

        builder.Property(x => x.Telefono)
            .HasColumnName("telefono")
            .HasMaxLength(30);

        builder.Property(x => x.Email)
            .HasColumnName("email")
            .HasMaxLength(150);

        builder.Property(x => x.Direccion)
            .HasColumnName("direccion")
            .HasMaxLength(250);

        builder.Property(x => x.ContactoEmergenciaNombre)
            .HasColumnName("contacto_emergencia_nombre")
            .HasMaxLength(120);

        builder.Property(x => x.ContactoEmergenciaTelefono)
            .HasColumnName("contacto_emergencia_telefono")
            .HasMaxLength(30);

        builder.Property(x => x.EsMenor)
            .HasColumnName("es_menor")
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

        builder.Ignore(x => x.NombreCompleto);

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
