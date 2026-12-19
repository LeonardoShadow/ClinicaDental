using ClinicaDental.Domain.Entities.Operacion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class CuentaCobroDetalleConfiguration : IEntityTypeConfiguration<CuentaCobroDetalle>
{
    public void Configure(EntityTypeBuilder<CuentaCobroDetalle> builder)
    {
        builder.ToTable("cuenta_cobro_detalles", "operacion", tb =>
        {
            tb.HasTrigger("trg_cuenta_cobro_detalles_no_delete");
            tb.HasTrigger("trg_cuenta_cobro_detalles_updated_at");
            tb.HasTrigger("trg_detalles_recalcular_subtotal");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CuentaCobroId)
            .HasColumnName("cuenta_cobro_id")
            .IsRequired();

        builder.Property(x => x.ServicioId)
            .HasColumnName("servicio_id")
            .IsRequired();

        builder.Property(x => x.ProcedimientoClinicoId)
            .HasColumnName("procedimiento_clinico_id");

        builder.Property(x => x.DescripcionItem)
            .HasColumnName("descripcion_item")
            .HasMaxLength(180)
            .IsRequired();

        builder.Property(x => x.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(x => x.PrecioUnitario)
            .HasColumnName("precio_unitario")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.DescuentoLinea)
            .HasColumnName("descuento_linea")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.SubtotalLinea)
            .HasColumnName("subtotal_linea")
            .HasPrecision(10, 2)
            .HasComputedColumnSql("(((cantidad)::numeric * precio_unitario) - descuento_linea)", stored: true)
            .ValueGeneratedOnAddOrUpdate();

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

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.HasOne(x => x.CuentaCobro)
            .WithMany(c => c.Detalles)
            .HasForeignKey(x => x.CuentaCobroId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Servicio)
            .WithMany()
            .HasForeignKey(x => x.ServicioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
