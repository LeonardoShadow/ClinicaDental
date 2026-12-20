using System.Globalization;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Security;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Domain.ReadModels;

namespace ClinicaDental.Web.Security;

public static class ApiEndpoints
{
    public sealed record ApiReservarCitaRequest(
        Guid ProfesionalId,
        Guid ServicioId,
        DateTimeOffset FechaHoraInicio,
        string? MotivoConsulta);

    public static IEndpointRouteBuilder MapClinicaApiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTimeOffset.UtcNow }))
            .AllowAnonymous();

        endpoints.MapGet("/api/horarios", HandleGetHorariosAsync)
            .AllowAnonymous();

        endpoints.MapPost("/api/citas/reservar", HandleReservarCitaAsync)
            .RequireAuthorization(AuthorizationPolicies.RequirePacienteActivo)
            .DisableAntiforgery();

        endpoints.MapGet("/api/reportes/dashboard", HandleGetDashboardAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireAdminActivo);

        endpoints.MapGet("/api/reportes/ingresos", HandleGetIngresosAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireCajaActiva);

        return endpoints;
    }

    private static async Task<IResult> HandleGetHorariosAsync(
        Guid profesionalId,
        Guid servicioId,
        string fecha,
        ICitaService citaService,
        CancellationToken cancellationToken)
    {
        if (profesionalId == Guid.Empty || servicioId == Guid.Empty)
        {
            return Results.BadRequest(new { error = "ProfesionalId y ServicioId son obligatorios." });
        }

        if (!DateOnly.TryParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedFecha))
        {
            return Results.BadRequest(new { error = "Formato de fecha inválido. Use yyyy-MM-dd." });
        }

        try
        {
            IReadOnlyList<HorarioDisponibleRow> slots = await citaService.ObtenerHorariosDisponiblesAsync(
                profesionalId,
                servicioId,
                parsedFecha,
                cancellationToken: cancellationToken);

            return Results.Ok(slots);
        }
        catch (DomainException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> HandleReservarCitaAsync(
        HttpContext httpContext,
        ApiReservarCitaRequest? body,
        IPacienteService pacienteService,
        ICitaService citaService,
        CancellationToken cancellationToken)
    {
        if (body is null || body.ProfesionalId == Guid.Empty || body.ServicioId == Guid.Empty)
        {
            return Results.BadRequest(new { error = "Datos de reserva incompletos." });
        }

        ActorContexto? actor = httpContext.User.ToActorContexto();
        if (actor is null)
        {
            return Results.Unauthorized();
        }

        Paciente? paciente = await pacienteService.ObtenerPerfilPropioAsync(actor.UsuarioId, cancellationToken);
        if (paciente is null)
        {
            return Results.BadRequest(new { error = "No existe un perfil de paciente asociado a la cuenta autenticada." });
        }

        string? motivo = string.IsNullOrWhiteSpace(body.MotivoConsulta)
            ? null
            : body.MotivoConsulta.Trim()[..Math.Min(body.MotivoConsulta.Trim().Length, 500)];

        try
        {
            Cita cita = await citaService.CrearCitaAsync(
                new CrearCitaRequest(
                    PacienteId: paciente.Id,
                    ProfesionalId: body.ProfesionalId,
                    ServicioId: body.ServicioId,
                    FechaHoraInicio: body.FechaHoraInicio,
                    CanalReserva: CanalReserva.Web,
                    MotivoConsultaInicial: motivo),
                actor,
                cancellationToken);

            return Results.Created(
                $"/paciente/citas",
                new
                {
                    cita.Id,
                    cita.CodigoReserva,
                    Estado = cita.Estado.ToDbValue(),
                    cita.FechaHoraInicio,
                    cita.FechaHoraFin
                });
        }
        catch (HorarioOcupadoException ex)
        {
            return Results.Conflict(new { code = "RN-15_HORARIO_OCUPADO", error = ex.Message });
        }
        catch (DomainException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> HandleGetDashboardAsync(
        HttpContext httpContext,
        IReporteService reporteService,
        CancellationToken cancellationToken)
    {
        ActorContexto? actor = httpContext.User.ToActorContexto();
        if (actor is null)
        {
            return Results.Unauthorized();
        }

        IReadOnlyList<DashboardResumenMensualRow> data = await reporteService.ObtenerDashboardMensualAsync(
            null,
            actor,
            cancellationToken);

        return Results.Ok(data);
    }

    private static async Task<IResult> HandleGetIngresosAsync(
        HttpContext httpContext,
        IReporteService reporteService,
        CancellationToken cancellationToken)
    {
        ActorContexto? actor = httpContext.User.ToActorContexto();
        if (actor is null)
        {
            return Results.Unauthorized();
        }

        IReadOnlyList<Reporte04IngresosPeriodoRow> data = await reporteService.ObtenerReporte04IngresosAsync(
            null,
            null,
            null,
            actor,
            cancellationToken);

        return Results.Ok(data);
    }
}
