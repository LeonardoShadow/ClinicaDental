using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class Cita
{
    public Guid Id { get; set; }
    public string CodigoReserva { get; set; } = string.Empty;
    public Guid PacienteId { get; set; }
    public Guid? TutorId { get; set; }
    public Guid ProfesionalId { get; set; }
    public Guid ServicioId { get; set; }
    public DateTimeOffset FechaHoraInicio { get; set; }
    public DateTimeOffset FechaHoraFin { get; set; }
    public int DuracionMinutos { get; set; }
    public decimal PrecioAcordado { get; set; }
    public CanalReserva CanalReserva { get; set; } = CanalReserva.Web;
    public EstadoCita Estado { get; set; } = EstadoCita.Pendiente;
    public bool EsAtencionInfantil { get; set; }
    public string? MotivoConsultaInicial { get; set; }
    public string? ObservacionesRecepcion { get; set; }
    public string? MotivoCancelacion { get; set; }
    public Guid? ConfirmadaPor { get; set; }
    public DateTimeOffset? ConfirmadaEn { get; set; }
    public DateTimeOffset? LlegadaEn { get; set; }
    public DateTimeOffset? CanceladaEn { get; set; }
    public Guid? CitaReprogramadaDeId { get; set; }
    public int VersionConcurrencia { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Paciente? Paciente { get; set; }
    public Tutor? Tutor { get; set; }
    public Profesional? Profesional { get; set; }
    public ServicioOdontologico? Servicio { get; set; }
    public Cita? CitaReprogramadaDe { get; set; }
    public ICollection<CitaEstadoHistorial> HistorialEstados { get; } = [];
}
