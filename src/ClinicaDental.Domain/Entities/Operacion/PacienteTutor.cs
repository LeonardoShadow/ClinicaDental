using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class PacienteTutor
{
    public Guid PacienteId { get; set; }
    public Guid TutorId { get; set; }
    public ParentescoTutor Parentesco { get; set; }
    public bool EsPrincipal { get; set; } = true;
    public bool AutorizadoReservas { get; set; } = true;
    public bool AutorizadoConsentimiento { get; set; } = true;
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }

    public Paciente? Paciente { get; set; }
    public Tutor? Tutor { get; set; }
}
