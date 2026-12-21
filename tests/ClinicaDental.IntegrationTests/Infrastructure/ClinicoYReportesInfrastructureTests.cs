using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.IntegrationTests.Infrastructure;

[Collection(PostgresFixtureDefinition.Name)]
public sealed class ClinicoYReportesInfrastructureTests(PostgresTestFixture fixture)
{
    private static readonly Guid OscarProfesionalId = Guid.Parse("30000000-0000-4000-8000-000000000001");
    private static readonly Guid GabrielaProfesionalId = Guid.Parse("30000000-0000-4000-8000-000000000003");
    private static readonly Guid MariaPacienteId = Guid.Parse("50000000-0000-4000-8000-000000000001");
    private static readonly Guid JorgePacienteId = Guid.Parse("50000000-0000-4000-8000-000000000002");

    [Fact]
    public async Task FnProfesionalTieneAcceso_ValidaRn08YExcluyeCitasPendientes()
    {
        // Dr. Oscar Cavero atendió a María López -> true
        bool oscarSobreMaria = await fixture.Clinico.ProfesionalTieneAccesoAsync(OscarProfesionalId, MariaPacienteId);
        // Dra. Gabriela Rojas (odontopediatra) no tiene cita ni autorización sobre María López (adulta) -> false
        bool gabrielaSobreMaria = await fixture.Clinico.ProfesionalTieneAccesoAsync(GabrielaProfesionalId, MariaPacienteId);
        // Jorge Pérez solo tiene una cita PENDIENTE (CIT-2026-0010) con Dr. Oscar Cavero -> false
        bool oscarSobreJorge = await fixture.Clinico.ProfesionalTieneAccesoAsync(OscarProfesionalId, JorgePacienteId);

        Assert.True(oscarSobreMaria);
        Assert.False(gabrielaSobreMaria);
        Assert.False(oscarSobreJorge);
    }

    [Fact]
    public async Task ExpedienteYAtencionesClinicas_SeMapeanConDiagnosticosYProcedimientos()
    {
        ExpedienteClinico? expediente = await fixture.Clinico.GetExpedienteByPacienteIdAsync(MariaPacienteId);
        Assert.NotNull(expediente);
        Assert.Equal("HC-2026-0001", expediente.NumeroExpediente);

        IReadOnlyList<AtencionClinica> atenciones = await fixture.Clinico.GetAtencionesPorExpedienteAsync(expediente.Id);
        IReadOnlyList<ConsentimientoInformado> consentimientos = await fixture.Clinico.GetConsentimientosPorExpedienteAsync(expediente.Id);
        IReadOnlyList<PlanTratamiento> planes = await fixture.Clinico.GetPlanesPorExpedienteAsync(expediente.Id);

        Assert.NotEmpty(atenciones);
        Assert.NotEmpty(consentimientos);
        Assert.NotEmpty(planes);
    }

    [Fact]
    public async Task TodasLas10VistasYFuncionReporte10_SeConsultanSinErroresDeMapeo()
    {
        IReadOnlyList<DashboardResumenMensualRow> dashboard = await fixture.Reportes.GetDashboardResumenMensualAsync();
        IReadOnlyList<Reporte01CitasFechaOdontologoRow> r01 = await fixture.Reportes.GetReporte01CitasFechaOdontologoAsync();
        IReadOnlyList<Reporte02PacientesProfesionalRow> r02 = await fixture.Reportes.GetReporte02PacientesProfesionalAsync();
        IReadOnlyList<Reporte03ServiciosSolicitadosRow> r03 = await fixture.Reportes.GetReporte03ServiciosSolicitadosAsync();
        IReadOnlyList<Reporte04IngresosPeriodoRow> r04 = await fixture.Reportes.GetReporte04IngresosPeriodoAsync();
        IReadOnlyList<Reporte05SaldosPendientesRow> r05 = await fixture.Reportes.GetReporte05SaldosPendientesAsync();
        IReadOnlyList<Reporte06CancelacionesInasistenciasRow> r06 = await fixture.Reportes.GetReporte06CancelacionesInasistenciasAsync();
        IReadOnlyList<Reporte07PacientesInfantilesRow> r07 = await fixture.Reportes.GetReporte07PacientesInfantilesAsync();
        IReadOnlyList<Reporte08CitasCanalRow> r08 = await fixture.Reportes.GetReporte08CitasCanalAsync();
        IReadOnlyList<Reporte09HistorialAtencionRow> r09 = await fixture.Reportes.GetReporte09HistorialAtencionesPacienteAsync(MariaPacienteId);
        IReadOnlyList<Reporte10OcupacionAgendaRow> r10 = await fixture.Reportes.GetReporte10OcupacionAgendaAsync(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31));

        Assert.NotEmpty(dashboard);
        Assert.NotEmpty(r01);
        Assert.NotEmpty(r02);
        Assert.NotEmpty(r03);
        Assert.NotEmpty(r04);
        Assert.NotEmpty(r05);
        Assert.NotEmpty(r06);
        Assert.NotEmpty(r07);
        Assert.NotEmpty(r08);
        Assert.NotEmpty(r09);
        Assert.NotEmpty(r10);
    }
}
