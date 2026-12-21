using ClinicaDental.Domain.Common;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.UnitTests.Domain;

public sealed class OperationResultAndExceptionsTests
{
    [Fact]
    public void OperationResult_OkYFail_ExponenEstadoCorrecto()
    {
        var ok = OperationResult.Ok();
        Assert.True(ok.Exitoso);
        Assert.Null(ok.MensajeError);

        var fail = OperationResult.Fail("Error de prueba", "RN-01");
        Assert.False(fail.Exitoso);
        Assert.Equal("Error de prueba", fail.MensajeError);
        Assert.Equal("RN-01", fail.CodigoError);

        var okGen = OperationResult.Ok(42);
        Assert.True(okGen.Exitoso);
        Assert.Equal(42, okGen.Valor);

        var failGen = OperationResult.Fail<int>("Fallo genérico", "ERR");
        Assert.False(failGen.Exitoso);
        Assert.Equal(0, failGen.Valor);
        Assert.Equal("Fallo genérico", failGen.MensajeError);
    }

    [Fact]
    public void ExcepcionesDominio_TienenCodigosSemanticos()
    {
        Assert.Equal("RN-01_HORARIO_OCUPADO", new HorarioOcupadoException().CodigoError);
        Assert.Equal("RN-08_ACCESO_CLINICO_DENEGADO", new AccesoClinicoDenegadoException().CodigoError);
        Assert.Equal("TRANSICION_CITA_INVALIDA", new TransicionCitaInvalidaException().CodigoError);
        Assert.Equal("RECURSO_NO_ENCONTRADO", new RecursoNoEncontradoException().CodigoError);
        Assert.Equal("CONFLICTO_CONCURRENCIA", new ConflictoConcurrenciaException().CodigoError);
        Assert.Equal("RN-12", new ReglaNegocioException("RN-12", "Sin borrado físico").CodigoError);
    }
}
