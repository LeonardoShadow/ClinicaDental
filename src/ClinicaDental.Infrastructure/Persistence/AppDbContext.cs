using ClinicaDental.Domain.Entities.Clinico;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Esquema: seguridad (6 tablas)
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<CuentaUsuario> CuentasUsuario => Set<CuentaUsuario>();
    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();
    public DbSet<BitacoraAuditoria> BitacoraAuditorias => Set<BitacoraAuditoria>();

    // Esquema: operacion (18 tablas)
    public DbSet<ConfiguracionClinica> ConfiguracionesClinica => Set<ConfiguracionClinica>();
    public DbSet<ContenidoPortal> ContenidosPortal => Set<ContenidoPortal>();
    public DbSet<Especialidad> Especialidades => Set<Especialidad>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<Profesional> Profesionales => Set<Profesional>();
    public DbSet<ProfesionalEspecialidad> ProfesionalEspecialidades => Set<ProfesionalEspecialidad>();
    public DbSet<ServicioOdontologico> ServiciosOdontologicos => Set<ServicioOdontologico>();
    public DbSet<ProfesionalServicio> ProfesionalServicios => Set<ProfesionalServicio>();
    public DbSet<HorarioLaboral> HorariosLaborales => Set<HorarioLaboral>();
    public DbSet<BloqueoAgenda> BloqueosAgenda => Set<BloqueoAgenda>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Tutor> Tutores => Set<Tutor>();
    public DbSet<PacienteTutor> PacienteTutores => Set<PacienteTutor>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<CitaEstadoHistorial> CitaEstadoHistoriales => Set<CitaEstadoHistorial>();
    public DbSet<CuentaCobro> CuentasCobro => Set<CuentaCobro>();
    public DbSet<CuentaCobroDetalle> CuentaCobroDetalles => Set<CuentaCobroDetalle>();
    public DbSet<Pago> Pagos => Set<Pago>();

    // Esquema: clinico (8 tablas)
    public DbSet<ExpedienteClinico> ExpedientesClinicos => Set<ExpedienteClinico>();
    public DbSet<AccesoClinicoAutorizado> AccesosClinicosAutorizados => Set<AccesoClinicoAutorizado>();
    public DbSet<ConsentimientoInformado> ConsentimientosInformados => Set<ConsentimientoInformado>();
    public DbSet<AtencionClinica> AtencionesClinicas => Set<AtencionClinica>();
    public DbSet<Diagnostico> Diagnosticos => Set<Diagnostico>();
    public DbSet<PlanTratamiento> PlanesTratamiento => Set<PlanTratamiento>();
    public DbSet<ProcedimientoClinico> ProcedimientosClinicos => Set<ProcedimientoClinico>();
    public DbSet<EvolucionClinica> EvolucionesClinicas => Set<EvolucionClinica>();

    // Vistas del sistema (10 vistas keyless)
    public DbSet<DashboardResumenMensualRow> DashboardResumenMensual => Set<DashboardResumenMensualRow>();
    public DbSet<Reporte01CitasFechaOdontologoRow> Reporte01CitasFechaOdontologo => Set<Reporte01CitasFechaOdontologoRow>();
    public DbSet<Reporte02PacientesProfesionalRow> Reporte02PacientesProfesional => Set<Reporte02PacientesProfesionalRow>();
    public DbSet<Reporte03ServiciosSolicitadosRow> Reporte03ServiciosSolicitados => Set<Reporte03ServiciosSolicitadosRow>();
    public DbSet<Reporte04IngresosPeriodoRow> Reporte04IngresosPeriodo => Set<Reporte04IngresosPeriodoRow>();
    public DbSet<Reporte05SaldosPendientesRow> Reporte05SaldosPendientes => Set<Reporte05SaldosPendientesRow>();
    public DbSet<Reporte06CancelacionesInasistenciasRow> Reporte06CancelacionesInasistencias => Set<Reporte06CancelacionesInasistenciasRow>();
    public DbSet<Reporte07PacientesInfantilesRow> Reporte07PacientesInfantiles => Set<Reporte07PacientesInfantilesRow>();
    public DbSet<Reporte08CitasCanalRow> Reporte08CitasCanal => Set<Reporte08CitasCanalRow>();
    public DbSet<Reporte09HistorialAtencionRow> Reporte09HistorialAtenciones => Set<Reporte09HistorialAtencionRow>();

    // Funciones helper keyless (ToView(null))
    public DbSet<HorarioDisponibleRow> HorariosDisponiblesQuery => Set<HorarioDisponibleRow>();
    public DbSet<Reporte10OcupacionAgendaRow> Reporte10OcupacionAgendaQuery => Set<Reporte10OcupacionAgendaRow>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTimeOffset>()
            .HaveConversion<UtcDateTimeOffsetConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
