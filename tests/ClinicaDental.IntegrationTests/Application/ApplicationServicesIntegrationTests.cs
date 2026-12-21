using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.IntegrationTests.Infrastructure;

namespace ClinicaDental.IntegrationTests.Application;

[Collection(PostgresFixtureDefinition.Name)]
public sealed class ApplicationServicesIntegrationTests(PostgresTestFixture fixture)
{
    private static readonly Guid OscarUsuarioId = Guid.Parse("10000000-0000-4000-8000-000000000001");
    private static readonly Guid SecretariaUsuarioId = Guid.Parse("10000000-0000-4000-8000-000000000004");
    private static readonly Guid MariaUsuarioId = Guid.Parse("10000000-0000-4000-8000-000000000005");

    private static readonly Guid OscarProfesionalId = Guid.Parse("30000000-0000-4000-8000-000000000001");
    private static readonly Guid GabrielaProfesionalId = Guid.Parse("30000000-0000-4000-8000-000000000003");
    private static readonly Guid ServicioConsultaGeneralId = Guid.Parse("40000000-0000-4000-8000-000000000001");
    private static readonly Guid ServicioConsultaInfantilId = Guid.Parse("40000000-0000-4000-8000-000000000007");
    private static readonly Guid MariaPacienteId = Guid.Parse("50000000-0000-4000-8000-000000000001");
    private static readonly Guid SofiaMenorId = Guid.Parse("50000000-0000-4000-8000-000000000005");
    private static readonly Guid MariaTutoraId = Guid.Parse("55000000-0000-4000-8000-000000000001");

    [Fact]
    public async Task Caso15_Concurrencia25ReservasSimultaneasMismoSlot_Exactamente1ExitoY24HorarioOcupado()
    {
        var secretaria = new ActorContexto(SecretariaUsuarioId, RolCodigo.Secretaria.ToDbValue());
        // Lunes 2027-01-11 09:00 America/La_Paz (horario laboral activo de Dr. Oscar)
        var slotInicio = new DateTimeOffset(2027, 1, 11, 9, 0, 0, TimeSpan.FromHours(-4));

        // Pre-limpieza idempotente por si una corrida anterior fue interrumpida antes del finally.
        var existentes = await fixture.CitaService.ObtenerAgendaAsync(
            slotInicio.AddMinutes(-1),
            slotInicio.AddMinutes(31),
            OscarProfesionalId,
            estado: null,
            secretaria);

        foreach (var previa in existentes.Where(c => c.Estado is EstadoCita.Pendiente or EstadoCita.Confirmada))
        {
            await fixture.CitaService.CambiarEstadoCitaAsync(
                previa.Id,
                EstadoCita.Cancelada,
                "Pre-limpieza idempotente test concurrencia Caso 15",
                secretaria);
        }

        var tareas = Enumerable.Range(0, 25)
            .Select(_ => Task.Run(async () =>
            {
                try
                {
                    var cita = await fixture.CitaService.CrearCitaAsync(
                        new CrearCitaRequest(
                            PacienteId: MariaPacienteId,
                            ProfesionalId: OscarProfesionalId,
                            ServicioId: ServicioConsultaGeneralId,
                            FechaHoraInicio: slotInicio,
                            CanalReserva: CanalReserva.Web,
                            MotivoConsultaInicial: "Prueba concurrencia Caso 15"),
                        secretaria);
                    return (Exito: true, Cita: (Cita?)cita, Error: (Exception?)null);
                }
                catch (Exception ex)
                {
                    return (Exito: false, Cita: (Cita?)null, Error: (Exception?)ex);
                }
            }))
            .ToArray();

        var resultados = await Task.WhenAll(tareas);

        var exitosos = resultados.Where(r => r.Exito).ToList();
        var ocupados = resultados.Where(r => r.Error is HorarioOcupadoException).ToList();

        try
        {
            Assert.Single(exitosos);
            Assert.Equal(24, ocupados.Count);
        }
        finally
        {
            // Liberar slot (Caso 8 / RN-07) para mantener idempotencia de la BD local
            foreach (var exito in exitosos)
            {
                if (exito.Cita is not null)
                {
                    await fixture.CitaService.CambiarEstadoCitaAsync(
                        exito.Cita.Id,
                        EstadoCita.Cancelada,
                        "Limpieza automática test concurrencia Caso 15",
                        secretaria);
                }
            }
        }
    }

    [Fact]
    public async Task Caso6_ReservarFueraDeHorarioLaboral_RechazadoPorTriggerRN02()
    {
        var maria = new ActorContexto(MariaUsuarioId, RolCodigo.Paciente.ToDbValue());
        // Lunes 2027-01-11 22:00 America/La_Paz (fuera de horario laboral)
        var fueraDeHorario = new DateTimeOffset(2027, 1, 11, 22, 0, 0, TimeSpan.FromHours(-4));

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            fixture.CitaService.CrearCitaAsync(
                new CrearCitaRequest(
                    PacienteId: MariaPacienteId,
                    ProfesionalId: OscarProfesionalId,
                    ServicioId: ServicioConsultaGeneralId,
                    FechaHoraInicio: fueraDeHorario),
                maria));
    }

    [Fact]
    public async Task Caso3YCaso5_CitaInfantilConTutorYOdontopediatra_YRechazoSiNoEsPediatra()
    {
        var maria = new ActorContexto(MariaUsuarioId, RolCodigo.Paciente.ToDbValue());
        var secretaria = new ActorContexto(SecretariaUsuarioId, RolCodigo.Secretaria.ToDbValue());
        // Martes 2027-01-12 10:00 America/La_Paz
        var slotInicio = new DateTimeOffset(2027, 1, 12, 10, 0, 0, TimeSpan.FromHours(-4));

        // RN-05: Dr. Oscar NO es odontopediatra -> debe fallar
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            fixture.CitaService.CrearCitaAsync(
                new CrearCitaRequest(
                    PacienteId: SofiaMenorId,
                    ProfesionalId: OscarProfesionalId,
                    ServicioId: ServicioConsultaInfantilId,
                    FechaHoraInicio: slotInicio,
                    TutorId: MariaTutoraId),
                maria));

        // Dra. Gabriela SÍ es odontopediatra -> éxito con tutor vinculado
        var citaInfantil = await fixture.CitaService.CrearCitaAsync(
            new CrearCitaRequest(
                PacienteId: SofiaMenorId,
                ProfesionalId: GabrielaProfesionalId,
                ServicioId: ServicioConsultaInfantilId,
                FechaHoraInicio: slotInicio,
                TutorId: MariaTutoraId,
                MotivoConsultaInicial: "Control infantil"),
            maria);

        try
        {
            Assert.Equal(EstadoCita.Pendiente, citaInfantil.Estado);
            Assert.Equal(MariaTutoraId, citaInfantil.TutorId);
            Assert.True(citaInfantil.EsAtencionInfantil);

            // Caso 7: Confirmación desde recepción
            var confirmada = await fixture.CitaService.CambiarEstadoCitaAsync(
                citaInfantil.Id,
                EstadoCita.Confirmada,
                "Confirmada en integración",
                secretaria);

            Assert.Equal(EstadoCita.Confirmada, confirmada.Estado);
        }
        finally
        {
            // Caso 8 / RN-07: Cancelación libera horario
            await fixture.CitaService.CambiarEstadoCitaAsync(
                citaInfantil.Id,
                EstadoCita.Cancelada,
                "Limpieza automática test Caso 3/7/8",
                secretaria);
        }
    }

    [Fact]
    public async Task Caso10_PagoParcialBs530MenosBs200_RecalculaSaldoBs330EnPostgreSql()
    {
        var secretaria = new ActorContexto(SecretariaUsuarioId, RolCodigo.Secretaria.ToDbValue());

        var cuenta = await fixture.PagoService.CrearCuentaCobroAsync(
            new CrearCuentaCobroRequest(
                PacienteId: MariaPacienteId,
                Detalles:
                [
                    new CuentaDetalleInputDto(ServicioConsultaGeneralId, "Limpieza y restauración (test Caso 10)", 1, 530m)
                ]),
            secretaria);

        Assert.Equal(530m, cuenta.TotalNeto);
        Assert.Equal(530m, cuenta.SaldoPendiente);

        var pagoResultado = await fixture.PagoService.RegistrarPagoAsync(
            new RegistrarPagoRequest(cuenta.Id, 200m, MetodoPago.Qr, "QR-INT-530"),
            secretaria);

        try
        {
            Assert.Equal(200m, pagoResultado.Pago.Monto);
            Assert.Equal(200m, pagoResultado.CuentaActualizada.TotalPagado);
            Assert.Equal(330m, pagoResultado.CuentaActualizada.SaldoPendiente);
            Assert.Equal(EstadoCuentaCobro.Parcial, pagoResultado.CuentaActualizada.Estado);
        }
        finally
        {
            // Anular pago de prueba (RN-12: nunca DELETE físico)
            var cuentaTrasAnulacion = await fixture.PagoService.AnularPagoAsync(
                cuenta.Id,
                pagoResultado.Pago.Id,
                "Limpieza automática test Caso 10",
                secretaria);

            Assert.Equal(530m, cuentaTrasAnulacion.SaldoPendiente);
        }
    }

    [Fact]
    public async Task Caso12YCaso13_DobleRolOscarCavero_AdminVeIngresosPeroBloqueadoEnReporte09Clinico()
    {
        var oscarAdmin = new ActorContexto(OscarUsuarioId, RolCodigo.Administrador.ToDbValue());
        var oscarOdontologo = new ActorContexto(OscarUsuarioId, RolCodigo.Odontologo.ToDbValue());

        // Caso 13: Como ADMINISTRADOR puede consultar Reporte 4 de ingresos
        var ingresos = await fixture.ReporteService.ObtenerReporte04IngresosAsync(null, null, null, oscarAdmin);
        Assert.NotNull(ingresos);

        // RN-08: Como ADMINISTRADOR está bloqueado del Reporte 9 clínico
        await Assert.ThrowsAsync<AccesoClinicoDenegadoException>(() =>
            fixture.ReporteService.ObtenerReporte09HistorialClinicoAsync(MariaPacienteId, oscarAdmin));

        // Como ODONTOLOGO con acceso autorizado a María sí puede consultar Reporte 9
        var historial = await fixture.ReporteService.ObtenerReporte09HistorialClinicoAsync(MariaPacienteId, oscarOdontologo);
        Assert.NotNull(historial);
    }
}
