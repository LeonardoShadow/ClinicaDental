using ClinicaDental.Domain.Enums;

namespace ClinicaDental.UnitTests.Domain;

public sealed class DomainEnumExtensionsTests
{
    [Fact]
    public void TodosLosEnums_RoundTripDbValue_EsBidireccional()
    {
        foreach (var v in Enum.GetValues<RolCodigo>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseRolCodigo(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<ModuloPermiso>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseModuloPermiso(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<AccionAuditoria>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseAccionAuditoria(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<AreaAtencion>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseAreaAtencion(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<TipoBloqueo>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseTipoBloqueo(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<SexoPaciente>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseSexoPaciente(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<ParentescoTutor>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseParentescoTutor(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<CanalReserva>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseCanalReserva(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<EstadoCita>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseEstadoCita(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<TipoDiagnostico>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseTipoDiagnostico(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<SeveridadDiagnostico>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseSeveridadDiagnostico(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<EstadoPlanTratamiento>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseEstadoPlanTratamiento(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<EstadoProcedimiento>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseEstadoProcedimiento(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<EstadoCuentaCobro>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseEstadoCuentaCobro(v.ToDbValue()));
        }

        foreach (var v in Enum.GetValues<MetodoPago>())
        {
            Assert.Equal(v, DomainEnumExtensions.ParseMetodoPago(v.ToDbValue()));
        }
    }

    [Fact]
    public void ParseEstadoCita_ValorDesconocido_LanzaArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DomainEnumExtensions.ParseEstadoCita("INVALIDO"));
    }

    [Fact]
    public void ValoresSqlCriticos_CoincidenConOpcion7()
    {
        Assert.Equal("EN_ESPERA", EstadoCita.EnEspera.ToDbValue());
        Assert.Equal("NO_ASISTIO", EstadoCita.NoAsistio.ToDbValue());
        Assert.Equal("SOFT_DELETE", AccionAuditoria.SoftDelete.ToDbValue());
        Assert.Equal("BLOQUEO_CLINICA", TipoBloqueo.BloqueoClinica.ToDbValue());
        Assert.Equal("TUTOR_LEGAL", ParentescoTutor.TutorLegal.ToDbValue());
        Assert.Equal("QR", MetodoPago.Qr.ToDbValue());
    }
}
