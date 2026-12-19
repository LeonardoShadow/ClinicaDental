using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Clinico;

internal sealed class DiagnosticoConfiguration : IEntityTypeConfiguration<Diagnostico>
{
    public void Configure(EntityTypeBuilder<Diagnostico> builder)
    {
        builder.ToTable("diagnosticos", "clinico", tb =>
        {
            tb.HasTrigger("trg_diagnosticos_no_delete");
            tb.HasTrigger("trg_diagnosticos_updated_at");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.AtencionId)
            .HasColumnName("atencion_id")
            .IsRequired();

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.CodigoCie)
            .HasColumnName("codigo_cie")
            .HasMaxLength(20);

        builder.Property(x => x.Tipo)
            .HasColumnName("tipo")
            .HasMaxLength(15)
            .HasConversion(DomainEnumConverters.TipoDiagnostico)
            .IsRequired();

        builder.Property(x => x.Descripcion)
            .HasColumnName("descripcion")
            .IsRequired();

        builder.Property(x => x.Severidad)
            .HasColumnName("severidad")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.SeveridadDiagnostico);

        builder.Property(x => x.PiezaDentalFdi)
            .HasColumnName("pieza_dental_fdi");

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

        builder.HasOne(x => x.Atencion)
            .WithMany(a => a.Diagnosticos)
            .HasForeignKey(x => x.AtencionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
