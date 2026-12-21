namespace ClinicaDental.Application.Patterns.Strategy;

public enum TipoDescuento
{
    Ninguno,
    Porcentaje,
    MontoFijo
}

public sealed record DescuentoCalculo(
    decimal PorcentajeAplicado,
    decimal MontoDescuento,
    decimal TotalNeto);

public interface IDescuentoStrategy
{
    TipoDescuento Tipo { get; }
    DescuentoCalculo Calcular(decimal subtotal, decimal valor);
}

public interface IDescuentoStrategyResolver
{
    IDescuentoStrategy Resolver(TipoDescuento tipo);
}
