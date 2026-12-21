namespace ClinicaDental.Domain.Common;

public class OperationResult
{
    public bool Exitoso { get; }
    public string? MensajeError { get; }
    public string? CodigoError { get; }

    protected OperationResult(bool exitoso, string? mensajeError = null, string? codigoError = null)
    {
        Exitoso = exitoso;
        MensajeError = mensajeError;
        CodigoError = codigoError;
    }

    public static OperationResult Ok() => new(true);

    public static OperationResult Fail(string mensajeError, string? codigoError = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mensajeError);
        return new(false, mensajeError, codigoError);
    }

    public static OperationResult<T> Ok<T>(T valor) => new(true, valor);

    public static OperationResult<T> Fail<T>(string mensajeError, string? codigoError = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mensajeError);
        return new(false, default, mensajeError, codigoError);
    }
}

public sealed class OperationResult<T> : OperationResult
{
    public T? Valor { get; }

    internal OperationResult(bool exitoso, T? valor, string? mensajeError = null, string? codigoError = null)
        : base(exitoso, mensajeError, codigoError)
    {
        Valor = valor;
    }
}
