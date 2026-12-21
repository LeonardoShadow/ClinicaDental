using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Infrastructure.Persistence;
using ClinicaDental.Infrastructure.Persistence.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.IntegrationTests.Infrastructure;

[Collection(PostgresFixtureDefinition.Name)]
public sealed class OperacionYCitasInfrastructureTests(PostgresTestFixture fixture)
{
    private static readonly Guid OscarProfesionalId = Guid.Parse("30000000-0000-4000-8000-000000000001");
    private static readonly Guid GabrielaProfesionalId = Guid.Parse("30000000-0000-4000-8000-000000000003");
    private static readonly Guid ServicioConsultaGeneralId = Guid.Parse("40000000-0000-4000-8000-000000000001");
    private static readonly Guid ServicioConsultaInfantilId = Guid.Parse("40000000-0000-4000-8000-000000000007");
    private static readonly Guid MariaPacienteId = Guid.Parse("50000000-0000-4000-8000-000000000001");
    private static readonly Guid JorgePacienteId = Guid.Parse("50000000-0000-4000-8000-000000000002");
    private static readonly Guid SofiaMenorId = Guid.Parse("50000000-0000-4000-8000-000000000005");
    private static readonly Guid MariaTutoraId = Guid.Parse("55000000-0000-4000-8000-000000000001");
    private static readonly Guid MariaUsuarioId = Guid.Parse("10000000-0000-4000-8000-000000000005");

    [Fact]
    public async Task CatalogosOperativosYDependientes_SeCarganDesdePostgreSql()
    {
        ConfiguracionClinica? config = await fixture.Citas.GetConfiguracionClinicaAsync();
        IReadOnlyList<Profesional> profesionales = await fixture.Citas.GetProfesionalesActivosAsync(soloVisiblesPortal: true);
        IReadOnlyList<ServicioOdontologico> servicios = await fixture.Citas.GetServiciosActivosAsync(soloVisiblesPortal: true);
        IReadOnlyList<Paciente> dependientes = await fixture.Pacientes.GetDependientesPorTutorUsuarioIdAsync(MariaUsuarioId);

        Assert.NotNull(config);
        Assert.Equal("America/La_Paz", config.ZonaHoraria);
        Assert.Equal(3, profesionales.Count);
        Assert.Equal(10, servicios.Count);
        Assert.Contains(dependientes, p => p.Id == SofiaMenorId);
    }

    [Fact]
    public async Task FnObtenerHorariosDisponibles_RetornaSlotsValidosParaDiaHabil()
    {
        // Lunes 2026-12-21 (día hábil con horarios 08:00-12:00 y 14:00-18:30)
        DateOnly lunes = new(2026, 12, 21);
        IReadOnlyList<HorarioDisponibleRow> slots = await fixture.Citas.GetHorariosDisponiblesAsync(
            OscarProfesionalId,
            ServicioConsultaGeneralId,
            lunes);

        Assert.NotEmpty(slots);
        Assert.All(slots, s => Assert.Equal(TimeSpan.FromMinutes(30), s.FechaHoraFin - s.FechaHoraInicio));
    }

    [Fact]
    public async Task Rn01YRn15_SolapamientoGist23P01_SeTraduceAHorarioOcupadoException()
    {
        DateTimeOffset inicio = new(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(-4));
        DateTimeOffset fin = inicio.AddMinutes(30);

        HorarioOcupadoException ex = await Assert.ThrowsAsync<HorarioOcupadoException>(() =>
            fixture.RunRolledBackAsync(async (uow, ct) =>
            {
                Cita primera = await uow.Citas.AddCitaAsync(new Cita
                {
                    PacienteId = MariaPacienteId,
                    ProfesionalId = OscarProfesionalId,
                    ServicioId = ServicioConsultaGeneralId,
                    FechaHoraInicio = inicio,
                    FechaHoraFin = fin,
                    DuracionMinutos = 30,
                    PrecioAcordado = 100.00m,
                    CanalReserva = CanalReserva.Web,
                    Estado = EstadoCita.Pendiente
                }, ct);

                Assert.StartsWith("CIT-", primera.CodigoReserva, StringComparison.Ordinal);
                Assert.False(primera.EsAtencionInfantil);

                // Segunda cita solapada sobre el mismo profesional -> GiST 23P01
                await uow.Citas.AddCitaAsync(new Cita
                {
                    PacienteId = JorgePacienteId,
                    ProfesionalId = OscarProfesionalId,
                    ServicioId = ServicioConsultaGeneralId,
                    FechaHoraInicio = inicio.AddMinutes(15),
                    FechaHoraFin = fin.AddMinutes(15),
                    DuracionMinutos = 30,
                    PrecioAcordado = 100.00m,
                    CanalReserva = CanalReserva.Web,
                    Estado = EstadoCita.Pendiente
                }, ct);
            }));

        Assert.Equal("RN-01_HORARIO_OCUPADO", ex.CodigoError);
    }

    [Fact]
    public async Task TriggerCitasInfantilYConcurrenciaOptimista_FuncionanCorrectamente()
    {
        DateTimeOffset inicio = new(2026, 12, 22, 10, 0, 0, TimeSpan.FromHours(-4));
        DateTimeOffset fin = inicio.AddMinutes(30);

        await fixture.RunRolledBackAsync(async (uow, ct) =>
        {
            Cita citaInfantil = await uow.Citas.AddCitaAsync(new Cita
            {
                PacienteId = SofiaMenorId,
                TutorId = MariaTutoraId,
                ProfesionalId = GabrielaProfesionalId,
                ServicioId = ServicioConsultaInfantilId,
                FechaHoraInicio = inicio,
                FechaHoraFin = fin,
                DuracionMinutos = 30,
                PrecioAcordado = 120.00m,
                CanalReserva = CanalReserva.Web,
                Estado = EstadoCita.Pendiente,
                EsAtencionInfantil = false // El trigger debe sincronizarlo a true
            }, ct);

            Assert.True(citaInfantil.EsAtencionInfantil);
            Assert.Equal(1, citaInfantil.VersionConcurrencia);

            // Actualización válida: PENDIENTE -> CONFIRMADA incrementa version_concurrencia
            citaInfantil.Estado = EstadoCita.Confirmada;
            Cita confirmada = await uow.Citas.UpdateCitaAsync(citaInfantil, ct);
            Assert.Equal(2, confirmada.VersionConcurrencia);
            Assert.NotNull(confirmada.ConfirmadaEn);

            // Actualización con versión obsoleta (1 en lugar de 2) -> ConflictoConcurrenciaException
            var copiaObsoleta = new Cita
            {
                Id = confirmada.Id,
                CodigoReserva = confirmada.CodigoReserva,
                PacienteId = confirmada.PacienteId,
                TutorId = confirmada.TutorId,
                ProfesionalId = confirmada.ProfesionalId,
                ServicioId = confirmada.ServicioId,
                FechaHoraInicio = confirmada.FechaHoraInicio,
                FechaHoraFin = confirmada.FechaHoraFin,
                DuracionMinutos = confirmada.DuracionMinutos,
                PrecioAcordado = confirmada.PrecioAcordado,
                CanalReserva = confirmada.CanalReserva,
                Estado = EstadoCita.EnEspera,
                EsAtencionInfantil = confirmada.EsAtencionInfantil,
                VersionConcurrencia = 1,
                CreatedAt = confirmada.CreatedAt,
                UpdatedAt = confirmada.UpdatedAt
            };

            await Assert.ThrowsAsync<ConflictoConcurrenciaException>(() =>
                uow.Citas.UpdateCitaAsync(copiaObsoleta, ct));
        });
    }

    [Fact]
    public async Task Rn12_BorradoFisicoEnCitas_EsBloqueadoYTraducidoAReglaNegocioRn12()
    {
        await using AppDbContext context = await fixture.ContextFactory.CreateDbContextAsync();
        var strategy = context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await context.Database.BeginTransactionAsync();

            Cita citaSemilla = await context.Citas.FirstAsync(c => c.CodigoReserva == "CIT-2026-0001");
            context.Citas.Remove(citaSemilla);

            DbUpdateException dbEx = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            DomainException? translated = PostgresExceptionTranslator.TryTranslate(dbEx);

            var rnEx = Assert.IsType<ReglaNegocioException>(translated);
            Assert.Equal("RN-12", rnEx.CodigoError);

            await tx.RollbackAsync();
        });
    }
}
