using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class PagoConfiguration : IEntityTypeConfiguration<Pago>
{
    public void Configure(EntityTypeBuilder<Pago> builder)
    {
        builder.ToTable("pagos", "operacion", tb =>
        {
            tb.HasTrigger("trg_pagos_no_delete");
            tb.HasTrigger("trg_pagos_recalcular_saldo");
            tb.HasTrigger("trg_pagos_updated_at");
            tb.HasTrigger("trg_pagos_validar");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.NumeroComprobante)
            .HasColumnName("numero_comprobante")
            .HasMaxLength(30)
            .HasDefaultValueSql("('REC-'::text || upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.CuentaCobroId)
            .HasColumnName("cuenta_cobro_id")
            .IsRequired();

        builder.Property(x => x.PacienteId)
            .HasColumnName("paciente_id")
            .IsRequired();

        builder.Property(x => x.Monto)
            .HasColumnName("monto")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.Moneda)
            .HasColumnName("moneda")
            .HasColumnType("character(3)")
            .HasMaxLength(3)
            .IsFixedLength()
            .IsRequired();

        builder.Property(x => x.MetodoPago)
            .HasColumnName("metodo_pago")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.MetodoPago)
            .IsRequired();

        builder.Property(x => x.ReferenciaOperacion)
            .HasColumnName("referencia_operacion")
            .HasMaxLength(100);

        builder.Property(x => x.FechaPago)
            .HasColumnName("fecha_pago")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.Anulado)
            .HasColumnName("anulado")
            .IsRequired();

        builder.Property(x => x.AnuladoEn)
            .HasColumnName("anulado_en");

        builder.Property(x => x.MotivoAnulacion)
            .HasColumnName("motivo_anulacion")
            .HasMaxLength(250);

        builder.Property(x => x.Observaciones)
            .HasColumnName("observaciones")
            .HasMaxLength(300);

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

        builder.HasOne(x => x.CuentaCobro)
            .WithMany(c => c.Pagos)
            .HasForeignKey(x => x.CuentaCobroId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Paciente)
            .WithMany()
            .HasForeignKey(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
