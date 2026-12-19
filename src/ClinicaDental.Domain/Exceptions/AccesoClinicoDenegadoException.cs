namespace ClinicaDental.Domain.Exceptions;

public sealed class AccesoClinicoDenegadoException : DomainException
{
    public AccesoClinicoDenegadoException()
        : base("RN-08_ACCESO_CLINICO_DENEGADO", "Acceso denegado a información clínica confidencial.")
    {
    }

    public AccesoClinicoDenegadoException(string message)
        : base("RN-08_ACCESO_CLINICO_DENEGADO", message)
    {
    }

    public AccesoClinicoDenegadoException(string message, Exception innerException)
        : base("RN-08_ACCESO_CLINICO_DENEGADO", message, innerException)
    {
    }
}
