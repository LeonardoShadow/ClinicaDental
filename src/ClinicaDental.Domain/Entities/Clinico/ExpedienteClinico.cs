using ClinicaDental.Domain.Entities.Operacion;

namespace ClinicaDental.Domain.Entities.Clinico;

public sealed class ExpedienteClinico
{
    public Guid Id { get; set; }
    public Guid PacienteId { get; set; }
    public string NumeroExpediente { get; set; } = string.Empty;
    public string? GrupoSanguineo { get; set; }
    public string? AntecedentesMedicos { get; set; }
    public string? Alergias { get; set; }
    public string? MedicamentosActuales { get; set; }
    public string? AntecedentesOdontologicos { get; set; }
    public string? ObservacionesGenerales { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Paciente? Paciente { get; set; }
    public ICollection<AccesoClinicoAutorizado> AccesosAutorizados { get; } = [];
    public ICollection<ConsentimientoInformado> Consentimientos { get; } = [];
    public ICollection<AtencionClinica> Atenciones { get; } = [];
    public ICollection<PlanTratamiento> PlanesTratamiento { get; } = [];
    public ICollection<EvolucionClinica> Evoluciones { get; } = [];
}
