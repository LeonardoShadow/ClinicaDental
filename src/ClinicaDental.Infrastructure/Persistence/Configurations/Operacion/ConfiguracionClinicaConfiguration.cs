using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class ConfiguracionClinicaConfiguration : IEntityTypeConfiguration<ConfiguracionClinica>
{
    public void Configure(EntityTypeBuilder<ConfiguracionClinica> builder)
    {
        builder.ToTable("configuracion_clinica", "operacion", tb =>
        {
            tb.HasTrigger("trg_configuracion_clinica_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.NombreClinica)
            .HasColumnName("nombre_clinica")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.ZonaHoraria)
            .HasColumnName("zona_horaria")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.DescripcionInstitucional)
            .HasColumnName("descripcion_institucional");

        builder.Property(x => x.SeccionOdontopediatria)
            .HasColumnName("seccion_odontopediatria");

        builder.Property(x => x.Direccion)
            .HasColumnName("direccion")
            .HasMaxLength(250);

        builder.Property(x => x.TelefonoContacto)
            .HasColumnName("telefono_contacto")
            .HasMaxLength(30);

        builder.Property(x => x.WhatsappContacto)
            .HasColumnName("whatsapp_contacto")
            .HasMaxLength(30);

        builder.Property(x => x.EmailContacto)
            .HasColumnName("email_contacto")
            .HasMaxLength(150);

        builder.Property(x => x.HorarioAtencionTexto)
            .HasColumnName("horario_atencion_texto")
            .HasMaxLength(300);

        builder.Property(x => x.PoliticaCancelacionHoras)
            .HasColumnName("politica_cancelacion_horas")
            .IsRequired();

        builder.Property(x => x.IntervaloSlotMinutos)
            .HasColumnName("intervalo_slot_minutos")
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
    }
}
