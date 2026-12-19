namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class CuentaCobroDetalle
{
    public Guid Id { get; set; }
    public Guid CuentaCobroId { get; set; }
    public Guid ServicioId { get; set; }
    public Guid? ProcedimientoClinicoId { get; set; }
    public string DescripcionItem { get; set; } = string.Empty;
    public int Cantidad { get; set; } = 1;
    public decimal PrecioUnitario { get; set; }
    public decimal DescuentoLinea { get; set; }
    public decimal SubtotalLinea { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public CuentaCobro? CuentaCobro { get; set; }
    public ServicioOdontologico? Servicio { get; set; }
}
