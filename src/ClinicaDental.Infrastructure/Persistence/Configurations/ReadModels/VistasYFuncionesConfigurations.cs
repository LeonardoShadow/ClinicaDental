using ClinicaDental.Domain.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.ReadModels;

internal sealed class DashboardResumenMensualRowConfiguration : IEntityTypeConfiguration<DashboardResumenMensualRow>
{
    public void Configure(EntityTypeBuilder<DashboardResumenMensualRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_dashboard_resumen_mensual", "operacion");

        builder.Property(x => x.PeriodoMes).HasColumnName("periodo_mes");
        builder.Property(x => x.PacientesRegistradosActivos).HasColumnName("pacientes_registrados_activos");
        builder.Property(x => x.CitasProgramadas).HasColumnName("citas_programadas");
        builder.Property(x => x.AtencionesRealizadas).HasColumnName("atenciones_realizadas");
        builder.Property(x => x.IngresosBob).HasColumnName("ingresos_bob");
        builder.Property(x => x.SaldoPendienteTotalBob).HasColumnName("saldo_pendiente_total_bob");
    }
}

internal sealed class Reporte01Configuration : IEntityTypeConfiguration<Reporte01CitasFechaOdontologoRow>
{
    public void Configure(EntityTypeBuilder<Reporte01CitasFechaOdontologoRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_01_citas_fecha_odontologo", "operacion");

        builder.Property(x => x.FechaLocal).HasColumnName("fecha_local");
        builder.Property(x => x.ProfesionalId).HasColumnName("profesional_id");
        builder.Property(x => x.Odontologo).HasColumnName("odontologo");
        builder.Property(x => x.Especialidad).HasColumnName("especialidad");
        builder.Property(x => x.Estado).HasColumnName("estado");
        builder.Property(x => x.CantidadCitas).HasColumnName("cantidad_citas");
    }
}

internal sealed class Reporte02Configuration : IEntityTypeConfiguration<Reporte02PacientesProfesionalRow>
{
    public void Configure(EntityTypeBuilder<Reporte02PacientesProfesionalRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_02_pacientes_por_profesional", "operacion");

        builder.Property(x => x.ProfesionalId).HasColumnName("profesional_id");
        builder.Property(x => x.Odontologo).HasColumnName("odontologo");
        builder.Property(x => x.Especialidad).HasColumnName("especialidad");
        builder.Property(x => x.TotalAtencionesRealizadas).HasColumnName("total_atenciones_realizadas");
        builder.Property(x => x.PacientesUnicosAtendidos).HasColumnName("pacientes_unicos_atendidos");
    }
}

internal sealed class Reporte03Configuration : IEntityTypeConfiguration<Reporte03ServiciosSolicitadosRow>
{
    public void Configure(EntityTypeBuilder<Reporte03ServiciosSolicitadosRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_03_servicios_mas_solicitados", "operacion");

        builder.Property(x => x.ServicioId).HasColumnName("servicio_id");
        builder.Property(x => x.Codigo).HasColumnName("codigo");
        builder.Property(x => x.Servicio).HasColumnName("servicio");
        builder.Property(x => x.AreaAtencion).HasColumnName("area_atencion");
        builder.Property(x => x.DuracionMinutos).HasColumnName("duracion_minutos");
        builder.Property(x => x.PrecioReferencial).HasColumnName("precio_referencial");
        builder.Property(x => x.TotalSolicitudes).HasColumnName("total_solicitudes");
        builder.Property(x => x.TotalFinalizadas).HasColumnName("total_finalizadas");
        builder.Property(x => x.TotalCanceladas).HasColumnName("total_canceladas");
    }
}

internal sealed class Reporte04Configuration : IEntityTypeConfiguration<Reporte04IngresosPeriodoRow>
{
    public void Configure(EntityTypeBuilder<Reporte04IngresosPeriodoRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_04_ingresos_por_periodo", "operacion");

        builder.Property(x => x.FechaLocal).HasColumnName("fecha_local");
        builder.Property(x => x.PeriodoMes).HasColumnName("periodo_mes");
        builder.Property(x => x.MetodoPago).HasColumnName("metodo_pago");
        builder.Property(x => x.Moneda).HasColumnName("moneda");
        builder.Property(x => x.CantidadPagos).HasColumnName("cantidad_pagos");
        builder.Property(x => x.TotalIngresos).HasColumnName("total_ingresos");
    }
}

internal sealed class Reporte05Configuration : IEntityTypeConfiguration<Reporte05SaldosPendientesRow>
{
    public void Configure(EntityTypeBuilder<Reporte05SaldosPendientesRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_05_pacientes_saldos_pendientes", "operacion");

        builder.Property(x => x.CuentaCobroId).HasColumnName("cuenta_cobro_id");
        builder.Property(x => x.NumeroCuenta).HasColumnName("numero_cuenta");
        builder.Property(x => x.PacienteId).HasColumnName("paciente_id");
        builder.Property(x => x.CodigoPaciente).HasColumnName("codigo_paciente");
        builder.Property(x => x.Paciente).HasColumnName("paciente");
        builder.Property(x => x.Telefono).HasColumnName("telefono");
        builder.Property(x => x.FechaEmision).HasColumnName("fecha_emision");
        builder.Property(x => x.Subtotal).HasColumnName("subtotal");
        builder.Property(x => x.MontoDescuento).HasColumnName("monto_descuento");
        builder.Property(x => x.TotalNeto).HasColumnName("total_neto");
        builder.Property(x => x.TotalPagado).HasColumnName("total_pagado");
        builder.Property(x => x.SaldoPendiente).HasColumnName("saldo_pendiente");
        builder.Property(x => x.Estado).HasColumnName("estado");
    }
}

internal sealed class Reporte06Configuration : IEntityTypeConfiguration<Reporte06CancelacionesInasistenciasRow>
{
    public void Configure(EntityTypeBuilder<Reporte06CancelacionesInasistenciasRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_06_cancelaciones_inasistencias", "operacion");

        builder.Property(x => x.FechaLocal).HasColumnName("fecha_local");
        builder.Property(x => x.PeriodoMes).HasColumnName("periodo_mes");
        builder.Property(x => x.ProfesionalId).HasColumnName("profesional_id");
        builder.Property(x => x.Odontologo).HasColumnName("odontologo");
        builder.Property(x => x.Estado).HasColumnName("estado");
        builder.Property(x => x.Cantidad).HasColumnName("cantidad");
    }
}

internal sealed class Reporte07Configuration : IEntityTypeConfiguration<Reporte07PacientesInfantilesRow>
{
    public void Configure(EntityTypeBuilder<Reporte07PacientesInfantilesRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_07_pacientes_infantiles_atendidos", "operacion");

        builder.Property(x => x.FechaLocal).HasColumnName("fecha_local");
        builder.Property(x => x.PeriodoMes).HasColumnName("periodo_mes");
        builder.Property(x => x.ProfesionalId).HasColumnName("profesional_id");
        builder.Property(x => x.Odontologo).HasColumnName("odontologo");
        builder.Property(x => x.ServicioId).HasColumnName("servicio_id");
        builder.Property(x => x.Servicio).HasColumnName("servicio");
        builder.Property(x => x.AtencionesInfantiles).HasColumnName("atenciones_infantiles");
        builder.Property(x => x.PacientesInfantilesUnicos).HasColumnName("pacientes_infantiles_unicos");
    }
}

internal sealed class Reporte08Configuration : IEntityTypeConfiguration<Reporte08CitasCanalRow>
{
    public void Configure(EntityTypeBuilder<Reporte08CitasCanalRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_08_citas_por_canal", "operacion");

        builder.Property(x => x.PeriodoMes).HasColumnName("periodo_mes");
        builder.Property(x => x.CanalReserva).HasColumnName("canal_reserva");
        builder.Property(x => x.TotalCitas).HasColumnName("total_citas");
        builder.Property(x => x.CitasFinalizadas).HasColumnName("citas_finalizadas");
        builder.Property(x => x.CitasCanceladas).HasColumnName("citas_canceladas");
    }
}

internal sealed class Reporte09Configuration : IEntityTypeConfiguration<Reporte09HistorialAtencionRow>
{
    public void Configure(EntityTypeBuilder<Reporte09HistorialAtencionRow> builder)
    {
        builder.HasNoKey();
        builder.ToView("vw_reporte_09_historial_atenciones_paciente", "clinico");

        builder.Property(x => x.AtencionId).HasColumnName("atencion_id");
        builder.Property(x => x.ExpedienteId).HasColumnName("expediente_id");
        builder.Property(x => x.NumeroExpediente).HasColumnName("numero_expediente");
        builder.Property(x => x.PacienteId).HasColumnName("paciente_id");
        builder.Property(x => x.Paciente).HasColumnName("paciente");
        builder.Property(x => x.CitaId).HasColumnName("cita_id");
        builder.Property(x => x.ProfesionalId).HasColumnName("profesional_id");
        builder.Property(x => x.Odontologo).HasColumnName("odontologo");
        builder.Property(x => x.FechaAtencion).HasColumnName("fecha_atencion");
        builder.Property(x => x.MotivoConsulta).HasColumnName("motivo_consulta");
        builder.Property(x => x.EvaluacionClinica).HasColumnName("evaluacion_clinica");
        builder.Property(x => x.EvolucionObservaciones).HasColumnName("evolucion_observaciones");
        builder.Property(x => x.IndicacionesPaciente).HasColumnName("indicaciones_paciente");
        builder.Property(x => x.FechaProximaCitaSugerida).HasColumnName("fecha_proxima_cita_sugerida");
        builder.Property(x => x.DiagnosticosResumen).HasColumnName("diagnosticos_resumen");
        builder.Property(x => x.ProcedimientosResumen).HasColumnName("procedimientos_resumen");
    }
}

internal sealed class HorarioDisponibleRowConfiguration : IEntityTypeConfiguration<HorarioDisponibleRow>
{
    public void Configure(EntityTypeBuilder<HorarioDisponibleRow> builder)
    {
        builder.HasNoKey();
        builder.ToView(null);

        builder.Property(x => x.HoraInicioLocal).HasColumnName("hora_inicio_local");
        builder.Property(x => x.HoraFinLocal).HasColumnName("hora_fin_local");
        builder.Property(x => x.FechaHoraInicio).HasColumnName("fecha_hora_inicio");
        builder.Property(x => x.FechaHoraFin).HasColumnName("fecha_hora_fin");
    }
}

internal sealed class Reporte10OcupacionAgendaRowConfiguration : IEntityTypeConfiguration<Reporte10OcupacionAgendaRow>
{
    public void Configure(EntityTypeBuilder<Reporte10OcupacionAgendaRow> builder)
    {
        builder.HasNoKey();
        builder.ToView(null);

        builder.Property(x => x.ProfesionalId).HasColumnName("profesional_id");
        builder.Property(x => x.Odontologo).HasColumnName("odontologo");
        builder.Property(x => x.Fecha).HasColumnName("fecha");
        builder.Property(x => x.MinutosDisponibles).HasColumnName("minutos_disponibles");
        builder.Property(x => x.MinutosReservados).HasColumnName("minutos_reservados");
        builder.Property(x => x.PorcentajeOcupacion).HasColumnName("porcentaje_ocupacion");
    }
}
