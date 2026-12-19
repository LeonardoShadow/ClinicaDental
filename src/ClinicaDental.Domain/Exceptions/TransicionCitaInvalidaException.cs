namespace ClinicaDental.Domain.Exceptions;

public sealed class TransicionCitaInvalidaException : DomainException
{
    public TransicionCitaInvalidaException()
        : base("TRANSICION_CITA_INVALIDA", "La transición de estado solicitada para la cita no es válida.")
    {
    }

    public TransicionCitaInvalidaException(string message)
        : base("TRANSICION_CITA_INVALIDA", message)
    {
    }

    public TransicionCitaInvalidaException(string message, Exception innerException)
        : base("TRANSICION_CITA_INVALIDA", message, innerException)
    {
    }
}
