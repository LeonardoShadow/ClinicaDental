namespace ClinicaDental.Domain.Exceptions;

public sealed class RecursoNoEncontradoException : DomainException
{
    public RecursoNoEncontradoException()
        : base("RECURSO_NO_ENCONTRADO", "El recurso solicitado no fue encontrado.")
    {
    }

    public RecursoNoEncontradoException(string message)
        : base("RECURSO_NO_ENCONTRADO", message)
    {
    }

    public RecursoNoEncontradoException(string message, Exception innerException)
        : base("RECURSO_NO_ENCONTRADO", message, innerException)
    {
    }
}
