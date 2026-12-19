using ClinicaDental.Domain.Entities.Clinico;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class AccesoClinicoAutorizadoConfiguration : IEntityTypeConfiguration<AccesoClinicoAutorizado>
{
    public void Configure(EntityTypeBuilder<AccesoClinicoAutorizado> builder)
    {
        builder.ToTable("accesos_clinicos_autorizados", "clinico", tb =>
        {
            tb.HasTrigger("trg_accesos_clinicos_autorizados_no_delete");
            tb.HasTrigger("trg_accesos_clinicos_autorizados_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ExpedienteId)
            .HasColumnName("expediente_id")
            .IsRequired();

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.MotivoAutorizacion)
            .HasColumnName("motivo_autorizacion")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.VigenteDesde)
            .HasColumnName("vigente_desde")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.VigenteHasta)
            .HasColumnName("vigente_hasta");

        builder.Property(x => x.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(x => x.AutorizadoPor)
            .HasColumnName("autorizado_por");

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

        builder.HasOne(x => x.Expediente)
            .WithMany(e => e.AccesosAutorizados)
            .HasForeignKey(x => x.ExpedienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
