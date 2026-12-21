using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.Application.Patterns.Strategy;

public sealed class SinDescuentoStrategy : IDescuentoStrategy
{
    public TipoDescuento Tipo => TipoDescuento.Ninguno;

    public DescuentoCalculo Calcular(decimal subtotal, decimal valor)
    {
        if (subtotal < 0m)
        {
            throw new ReglaNegocioException("El subtotal no puede ser negativo.");
        }

        if (valor != 0m)
        {
            throw new ReglaNegocioException("El valor de descuento debe ser 0 cuando no se aplica descuento.");
        }

        var subtotalRedondeado = decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        return new DescuentoCalculo(0m, 0m, subtotalRedondeado);
    }
}

public sealed class PorcentajeDescuentoStrategy : IDescuentoStrategy
{
    public TipoDescuento Tipo => TipoDescuento.Porcentaje;

    public DescuentoCalculo Calcular(decimal subtotal, decimal valor)
    {
        if (subtotal < 0m)
        {
            throw new ReglaNegocioException("El subtotal no puede ser negativo.");
        }

        if (valor < 0m || valor > 100m)
        {
            throw new ReglaNegocioException("El porcentaje de descuento debe estar entre 0 y 100.");
        }

        var porcentaje = decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
        var monto = decimal.Round(subtotal * (porcentaje / 100m), 2, MidpointRounding.AwayFromZero);
        var totalNeto = Math.Max(0m, decimal.Round(subtotal - monto, 2, MidpointRounding.AwayFromZero));

        return new DescuentoCalculo(porcentaje, monto, totalNeto);
    }
}

public sealed class MontoFijoDescuentoStrategy : IDescuentoStrategy
{
    public TipoDescuento Tipo => TipoDescuento.MontoFijo;

    public DescuentoCalculo Calcular(decimal subtotal, decimal valor)
    {
        if (subtotal < 0m)
        {
            throw new ReglaNegocioException("El subtotal no puede ser negativo.");
        }

        if (valor < 0m)
        {
            throw new ReglaNegocioException("El monto de descuento no puede ser negativo.");
        }

        var monto = decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
        if (monto > subtotal)
        {
            throw new ReglaNegocioException("El monto de descuento no puede superar el subtotal de la cuenta.");
        }

        var porcentaje = subtotal > 0m
            ? decimal.Round((monto / subtotal) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        var totalNeto = decimal.Round(subtotal - monto, 2, MidpointRounding.AwayFromZero);

        return new DescuentoCalculo(porcentaje, monto, totalNeto);
    }
}

public sealed class DescuentoStrategyResolver : IDescuentoStrategyResolver
{
    private readonly Dictionary<TipoDescuento, IDescuentoStrategy> _strategies;

    public DescuentoStrategyResolver(IEnumerable<IDescuentoStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);
        _strategies = strategies.ToDictionary(s => s.Tipo);
    }

    public IDescuentoStrategy Resolver(TipoDescuento tipo)
    {
        if (_strategies.TryGetValue(tipo, out var strategy))
        {
            return strategy;
        }

        throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de descuento no soportado.");
    }
}
