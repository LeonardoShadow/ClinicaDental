namespace ClinicaDental.Domain.Exceptions;

public sealed class HorarioOcupadoException : DomainException
{
    public HorarioOcupadoException()
        : base("RN-01_HORARIO_OCUPADO", "El horario seleccionado ya fue ocupado por otra reserva.")
    {
    }

    public HorarioOcupadoException(string message)
        : base("RN-01_HORARIO_OCUPADO", message)
    {
    }

    public HorarioOcupadoException(string message, Exception innerException)
        : base("RN-01_HORARIO_OCUPADO", message, innerException)
    {
    }
}
