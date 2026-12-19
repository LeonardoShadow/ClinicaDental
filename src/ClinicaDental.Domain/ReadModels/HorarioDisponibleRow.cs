namespace ClinicaDental.Domain.ReadModels;

public sealed class HorarioDisponibleRow
{
    public TimeOnly HoraInicioLocal { get; set; }
    public TimeOnly HoraFinLocal { get; set; }
    public DateTimeOffset FechaHoraInicio { get; set; }
    public DateTimeOffset FechaHoraFin { get; set; }
}
