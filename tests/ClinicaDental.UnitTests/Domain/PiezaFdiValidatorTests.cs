using ClinicaDental.Domain.Validators;

namespace ClinicaDental.UnitTests.Domain;

public sealed class PiezaFdiValidatorTests
{
    [Theory]
    [InlineData(11)]
    [InlineData(18)]
    [InlineData(21)]
    [InlineData(28)]
    [InlineData(31)]
    [InlineData(38)]
    [InlineData(41)]
    [InlineData(48)]
    public void EsValida_PiezasPermanentesLimites_RetornaTrue(short pieza)
    {
        Assert.True(PiezaFdiValidator.EsPermanente(pieza));
        Assert.False(PiezaFdiValidator.EsTemporal(pieza));
        Assert.True(PiezaFdiValidator.EsValida(pieza));
    }

    [Theory]
    [InlineData(51)]
    [InlineData(55)]
    [InlineData(61)]
    [InlineData(65)]
    [InlineData(71)]
    [InlineData(75)]
    [InlineData(81)]
    [InlineData(85)]
    public void EsValida_PiezasTemporalesLimites_RetornaTrue(short pieza)
    {
        Assert.True(PiezaFdiValidator.EsTemporal(pieza));
        Assert.False(PiezaFdiValidator.EsPermanente(pieza));
        Assert.True(PiezaFdiValidator.EsValida(pieza));
    }

    [Fact]
    public void EsValida_CuentaExactaDe52PiezasFdiEnRango0A100()
    {
        var permanentes = 0;
        var temporales = 0;

        for (short p = 0; p <= 100; p++)
        {
            if (PiezaFdiValidator.EsPermanente(p))
            {
                permanentes++;
            }

            if (PiezaFdiValidator.EsTemporal(p))
            {
                temporales++;
            }
        }

        Assert.Equal(32, permanentes);
        Assert.Equal(20, temporales);
    }

    [Theory]
    [InlineData(-11)]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(19)]
    [InlineData(20)]
    [InlineData(29)]
    [InlineData(30)]
    [InlineData(39)]
    [InlineData(40)]
    [InlineData(49)]
    [InlineData(50)]
    [InlineData(56)]
    [InlineData(60)]
    [InlineData(66)]
    [InlineData(70)]
    [InlineData(76)]
    [InlineData(80)]
    [InlineData(86)]
    [InlineData(99)]
    public void EsValida_PiezasInvalidas_RetornaFalse(short pieza)
    {
        Assert.False(PiezaFdiValidator.EsValida(pieza));
        Assert.False(PiezaFdiValidator.EsValidaONula(pieza));
    }

    [Fact]
    public void EsValidaONula_ValorNulo_RetornaTrue()
    {
        Assert.True(PiezaFdiValidator.EsValidaONula(null));
    }
}
