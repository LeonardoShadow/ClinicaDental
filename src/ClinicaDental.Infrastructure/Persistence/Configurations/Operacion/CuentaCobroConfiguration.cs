using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class CuentaCobroConfiguration : IEntityTypeConfiguration<CuentaCobro>
{
    public void Configure(EntityTypeBuilder<CuentaCobro> builder)
    {
        builder.ToTable("cuentas_cobro", "operacion", tb =>
        {
            tb.HasTrigger("trg_cuentas_cobro_no_delete");
            tb.HasTrigger("trg_cuentas_cobro_updated_at");
            tb.HasTrigger("trg_cuentas_validar_descuento");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.NumeroCuenta)
            .HasColumnName("numero_cuenta")
            .HasMaxLength(30)
            .HasDefaultValueSql("('CTA-'::text || upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.PacienteId)
            .HasColumnName("paciente_id")
            .IsRequired();

        builder.Property(x => x.CitaId)
            .HasColumnName("cita_id");

        builder.Property(x => x.Subtotal)
            .HasColumnName("subtotal")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.PorcentajeDescuento)
            .HasColumnName("porcentaje_descuento")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.MontoDescuento)
            .HasColumnName("monto_descuento")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.TotalNeto)
            .HasColumnName("total_neto")
            .HasPrecision(10, 2)
            .HasComputedColumnSql("(subtotal - monto_descuento)", stored: true)
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(x => x.TotalPagado)
            .HasColumnName("total_pagado")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.SaldoPendiente)
            .HasColumnName("saldo_pendiente")
            .HasPrecision(10, 2)
            .HasComputedColumnSql("((subtotal - monto_descuento) - total_pagado)", stored: true)
            .ValueGeneratedOnAddOrUpdate();

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.EstadoCuentaCobro)
            .IsRequired();

        builder.Property(x => x.MotivoDescuento)
            .HasColumnName("motivo_descuento")
            .HasMaxLength(200);

        builder.Property(x => x.DescuentoAutorizadoPor)
            .HasColumnName("descuento_autorizado_por");

        builder.Property(x => x.AnuladaEn)
            .HasColumnName("anulada_en");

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

        builder.HasOne(x => x.Paciente)
            .WithMany(p => p.CuentasCobro)
            .HasForeignKey(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Cita)
            .WithMany()
            .HasForeignKey(x => x.CitaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
