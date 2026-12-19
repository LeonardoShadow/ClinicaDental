using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class CuentaCobro
{
    public Guid Id { get; set; }
    public string NumeroCuenta { get; set; } = string.Empty;
    public Guid PacienteId { get; set; }
    public Guid? CitaId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public decimal MontoDescuento { get; set; }
    public decimal TotalNeto { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal SaldoPendiente { get; set; }
    public EstadoCuentaCobro Estado { get; set; } = EstadoCuentaCobro.Pendiente;
    public string? MotivoDescuento { get; set; }
    public Guid? DescuentoAutorizadoPor { get; set; }
    public DateTimeOffset? AnuladaEn { get; set; }
    public string? MotivoAnulacion { get; set; }
    public string? Observaciones { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Paciente? Paciente { get; set; }
    public Cita? Cita { get; set; }
    public ICollection<CuentaCobroDetalle> Detalles { get; } = [];
    public ICollection<Pago> Pagos { get; } = [];
}
