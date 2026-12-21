using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class AccesoClinicoAutorizado
{
    public Guid Id { get; set; }
    public Guid ExpedienteId { get; set; }
    public Guid ProfesionalId { get; set; }
    public string MotivoAutorizacion { get; set; } = string.Empty;
    public DateTimeOffset VigenteDesde { get; set; }
    public DateTimeOffset? VigenteHasta { get; set; }
    public bool Activo { get; set; } = true;
    public Guid? AutorizadoPor { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ExpedienteClinico? Expediente { get; set; }
    public Profesional? Profesional { get; set; }
}
