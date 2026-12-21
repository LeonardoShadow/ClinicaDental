using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class CitaEstadoHistorial
{
    public Guid Id { get; set; }
    public Guid CitaId { get; set; }
    public EstadoCita? EstadoAnterior { get; set; }
    public EstadoCita EstadoNuevo { get; set; }
    public string? Observacion { get; set; }
    public Guid? CambiadoPor { get; set; }
    public DateTimeOffset CambiadoEn { get; set; }

    public Cita? Cita { get; set; }
}
