using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class Diagnostico
{
    public Guid Id { get; set; }
    public Guid AtencionId { get; set; }
    public Guid ProfesionalId { get; set; }
    public string? CodigoCie { get; set; }
    public TipoDiagnostico Tipo { get; set; } = TipoDiagnostico.Definitivo;
    public string Descripcion { get; set; } = string.Empty;
    public SeveridadDiagnostico? Severidad { get; set; }
    public short? PiezaDentalFdi { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public AtencionClinica? Atencion { get; set; }
    public Profesional? Profesional { get; set; }
}
