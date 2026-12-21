using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Pago
{
    public Guid Id { get; set; }
    public string NumeroComprobante { get; set; } = string.Empty;
    public Guid CuentaCobroId { get; set; }
    public Guid PacienteId { get; set; }
    public decimal Monto { get; set; }
    public string Moneda { get; set; } = "BOB";
    public MetodoPago MetodoPago { get; set; }
    public string? ReferenciaOperacion { get; set; }
    public DateTimeOffset FechaPago { get; set; }
    public bool Anulado { get; set; }
    public DateTimeOffset? AnuladoEn { get; set; }
    public string? MotivoAnulacion { get; set; }
    public string? Observaciones { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public CuentaCobro? CuentaCobro { get; set; }
    public Paciente? Paciente { get; set; }
}
