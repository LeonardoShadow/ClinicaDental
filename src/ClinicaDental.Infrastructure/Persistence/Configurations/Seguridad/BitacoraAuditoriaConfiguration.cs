using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Seguridad;

internal sealed class BitacoraAuditoriaConfiguration : IEntityTypeConfiguration<BitacoraAuditoria>
{
    public void Configure(EntityTypeBuilder<BitacoraAuditoria> builder)
    {
        builder.ToTable("bitacora_auditoria", "seguridad", tb =>
        {
            tb.HasTrigger("trg_auditoria_inmutable");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id");

        builder.Property(x => x.RolActivo)
            .HasColumnName("rol_activo")
            .HasMaxLength(30);

        builder.Property(x => x.Accion)
            .HasColumnName("accion")
            .HasMaxLength(40)
            .HasConversion(DomainEnumConverters.AccionAuditoria)
            .IsRequired();

        builder.Property(x => x.EsquemaOrigen)
            .HasColumnName("esquema_origen")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Entidad)
            .HasColumnName("entidad")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.RegistroId)
            .HasColumnName("registro_id")
            .HasMaxLength(64);

        builder.Property(x => x.ColumnasModificadas)
            .HasColumnName("columnas_modificadas")
            .HasColumnType("jsonb");

        builder.Property(x => x.ValoresAnteriores)
            .HasColumnName("valores_anteriores")
            .HasColumnType("jsonb");

        builder.Property(x => x.ValoresNuevos)
            .HasColumnName("valores_nuevos")
            .HasColumnType("jsonb");

        builder.Property(x => x.CorrelacionId)
            .HasColumnName("correlacion_id");

        builder.Property(x => x.IpOrigen)
            .HasColumnName("ip_origen")
            .HasMaxLength(45);

        builder.Property(x => x.UserAgent)
            .HasColumnName("user_agent")
            .HasMaxLength(300);

        builder.Property(x => x.Descripcion)
            .HasColumnName("descripcion")
            .HasMaxLength(300);

        builder.Property(x => x.OcurridoEn)
            .HasColumnName("ocurrido_en")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
