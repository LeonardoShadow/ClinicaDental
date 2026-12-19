namespace ClinicaDental.Domain.Exceptions;

public sealed class ReglaNegocioException : DomainException
{
    public ReglaNegocioException()
        : base("REGLA_NEGOCIO", "Se infringió una regla de negocio.")
    {
    }

    public ReglaNegocioException(string message)
        : base("REGLA_NEGOCIO", message)
    {
    }

    public ReglaNegocioException(string message, Exception innerException)
        : base("REGLA_NEGOCIO", message, innerException)
    {
    }

    public ReglaNegocioException(string codigoRegla, string message, Exception? innerException = null)
        : base(codigoRegla, message, innerException)
    {
    }
}
