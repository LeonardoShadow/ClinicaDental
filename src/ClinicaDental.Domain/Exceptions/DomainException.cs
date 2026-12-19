namespace ClinicaDental.Domain.Exceptions;

public class DomainException : Exception
{
    public string CodigoError { get; }

    public DomainException()
        : base("Error de dominio.")
    {
        CodigoError = "DOMAIN_ERROR";
    }

    public DomainException(string message)
        : base(message)
    {
        CodigoError = "DOMAIN_ERROR";
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
        CodigoError = "DOMAIN_ERROR";
    }

    public DomainException(string codigoError, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        CodigoError = string.IsNullOrWhiteSpace(codigoError) ? "DOMAIN_ERROR" : codigoError;
    }
}
