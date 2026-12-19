namespace ClinicaDental.Domain.Exceptions;

public sealed class ConflictoConcurrenciaException : DomainException
{
    public ConflictoConcurrenciaException()
        : base("CONFLICTO_CONCURRENCIA", "El registro fue modificado por otro usuario. Recargue e intente nuevamente.")
    {
    }

    public ConflictoConcurrenciaException(string message)
        : base("CONFLICTO_CONCURRENCIA", message)
    {
    }

    public ConflictoConcurrenciaException(string message, Exception innerException)
        : base("CONFLICTO_CONCURRENCIA", message, innerException)
    {
    }
}
