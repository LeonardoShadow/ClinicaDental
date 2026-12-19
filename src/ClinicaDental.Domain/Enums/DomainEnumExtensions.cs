namespace ClinicaDental.Domain.Enums;

/// <summary>
/// Conversión exacta 1:1 entre los enums de dominio y los valores CHECK UPPER_SNAKE_CASE de PostgreSQL (opcion7).
/// </summary>
public static class DomainEnumExtensions
{
    public static string ToDbValue(this RolCodigo value) => value switch
    {
        RolCodigo.Paciente => "PACIENTE",
        RolCodigo.Secretaria => "SECRETARIA",
        RolCodigo.Odontologo => "ODONTOLOGO",
        RolCodigo.Administrador => "ADMINISTRADOR",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "RolCodigo no soportado.")
    };

    public static RolCodigo ParseRolCodigo(string dbValue) => dbValue switch
    {
        "PACIENTE" => RolCodigo.Paciente,
        "SECRETARIA" => RolCodigo.Secretaria,
        "ODONTOLOGO" => RolCodigo.Odontologo,
        "ADMINISTRADOR" => RolCodigo.Administrador,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de RolCodigo inválido.")
    };

    public static string ToDbValue(this ModuloPermiso value) => value switch
    {
        ModuloPermiso.Portal => "PORTAL",
        ModuloPermiso.Seguridad => "SEGURIDAD",
        ModuloPermiso.Operacion => "OPERACION",
        ModuloPermiso.Clinico => "CLINICO",
        ModuloPermiso.Financiero => "FINANCIERO",
        ModuloPermiso.Reportes => "REPORTES",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "ModuloPermiso no soportado.")
    };

    public static ModuloPermiso ParseModuloPermiso(string dbValue) => dbValue switch
    {
        "PORTAL" => ModuloPermiso.Portal,
        "SEGURIDAD" => ModuloPermiso.Seguridad,
        "OPERACION" => ModuloPermiso.Operacion,
        "CLINICO" => ModuloPermiso.Clinico,
        "FINANCIERO" => ModuloPermiso.Financiero,
        "REPORTES" => ModuloPermiso.Reportes,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de ModuloPermiso inválido.")
    };

    public static string ToDbValue(this AccionAuditoria value) => value switch
    {
        AccionAuditoria.Insert => "INSERT",
        AccionAuditoria.Update => "UPDATE",
        AccionAuditoria.SoftDelete => "SOFT_DELETE",
        AccionAuditoria.Anulacion => "ANULACION",
        AccionAuditoria.CambioEstado => "CAMBIO_ESTADO",
        AccionAuditoria.AccesoClinico => "ACCESO_CLINICO",
        AccionAuditoria.LoginOk => "LOGIN_OK",
        AccionAuditoria.LoginFail => "LOGIN_FAIL",
        AccionAuditoria.Logout => "LOGOUT",
        AccionAuditoria.Pago => "PAGO",
        AccionAuditoria.Exportar => "EXPORTAR",
        AccionAuditoria.Otro => "OTRO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "AccionAuditoria no soportado.")
    };

    public static AccionAuditoria ParseAccionAuditoria(string dbValue) => dbValue switch
    {
        "INSERT" => AccionAuditoria.Insert,
        "UPDATE" => AccionAuditoria.Update,
        "SOFT_DELETE" => AccionAuditoria.SoftDelete,
        "ANULACION" => AccionAuditoria.Anulacion,
        "CAMBIO_ESTADO" => AccionAuditoria.CambioEstado,
        "ACCESO_CLINICO" => AccionAuditoria.AccesoClinico,
        "LOGIN_OK" => AccionAuditoria.LoginOk,
        "LOGIN_FAIL" => AccionAuditoria.LoginFail,
        "LOGOUT" => AccionAuditoria.Logout,
        "PAGO" => AccionAuditoria.Pago,
        "EXPORTAR" => AccionAuditoria.Exportar,
        "OTRO" => AccionAuditoria.Otro,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de AccionAuditoria inválido.")
    };

    public static string ToDbValue(this AreaAtencion value) => value switch
    {
        AreaAtencion.General => "GENERAL",
        AreaAtencion.Infantil => "INFANTIL",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "AreaAtencion no soportado.")
    };

    public static AreaAtencion ParseAreaAtencion(string dbValue) => dbValue switch
    {
        "GENERAL" => AreaAtencion.General,
        "INFANTIL" => AreaAtencion.Infantil,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de AreaAtencion inválido.")
    };

    public static string ToDbValue(this TipoBloqueo value) => value switch
    {
        TipoBloqueo.Feriado => "FERIADO",
        TipoBloqueo.Vacaciones => "VACACIONES",
        TipoBloqueo.Ausencia => "AUSENCIA",
        TipoBloqueo.Capacitacion => "CAPACITACION",
        TipoBloqueo.BloqueoClinica => "BLOQUEO_CLINICA",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "TipoBloqueo no soportado.")
    };

    public static TipoBloqueo ParseTipoBloqueo(string dbValue) => dbValue switch
    {
        "FERIADO" => TipoBloqueo.Feriado,
        "VACACIONES" => TipoBloqueo.Vacaciones,
        "AUSENCIA" => TipoBloqueo.Ausencia,
        "CAPACITACION" => TipoBloqueo.Capacitacion,
        "BLOQUEO_CLINICA" => TipoBloqueo.BloqueoClinica,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de TipoBloqueo inválido.")
    };

    public static string ToDbValue(this SexoPaciente value) => value switch
    {
        SexoPaciente.Masculino => "MASCULINO",
        SexoPaciente.Femenino => "FEMENINO",
        SexoPaciente.Otro => "OTRO",
        SexoPaciente.NoEspecifica => "NO_ESPECIFICA",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "SexoPaciente no soportado.")
    };

    public static SexoPaciente ParseSexoPaciente(string dbValue) => dbValue switch
    {
        "MASCULINO" => SexoPaciente.Masculino,
        "FEMENINO" => SexoPaciente.Femenino,
        "OTRO" => SexoPaciente.Otro,
        "NO_ESPECIFICA" => SexoPaciente.NoEspecifica,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de SexoPaciente inválido.")
    };

    public static string ToDbValue(this ParentescoTutor value) => value switch
    {
        ParentescoTutor.Padre => "PADRE",
        ParentescoTutor.Madre => "MADRE",
        ParentescoTutor.TutorLegal => "TUTOR_LEGAL",
        ParentescoTutor.Abuelo => "ABUELO",
        ParentescoTutor.Otro => "OTRO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "ParentescoTutor no soportado.")
    };

    public static ParentescoTutor ParseParentescoTutor(string dbValue) => dbValue switch
    {
        "PADRE" => ParentescoTutor.Padre,
        "MADRE" => ParentescoTutor.Madre,
        "TUTOR_LEGAL" => ParentescoTutor.TutorLegal,
        "ABUELO" => ParentescoTutor.Abuelo,
        "OTRO" => ParentescoTutor.Otro,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de ParentescoTutor inválido.")
    };

    public static string ToDbValue(this CanalReserva value) => value switch
    {
        CanalReserva.Web => "WEB",
        CanalReserva.Presencial => "PRESENCIAL",
        CanalReserva.Telefonico => "TELEFONICO",
        CanalReserva.Seguimiento => "SEGUIMIENTO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "CanalReserva no soportado.")
    };

    public static CanalReserva ParseCanalReserva(string dbValue) => dbValue switch
    {
        "WEB" => CanalReserva.Web,
        "PRESENCIAL" => CanalReserva.Presencial,
        "TELEFONICO" => CanalReserva.Telefonico,
        "SEGUIMIENTO" => CanalReserva.Seguimiento,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de CanalReserva inválido.")
    };

    public static string ToDbValue(this EstadoCita value) => value switch
    {
        EstadoCita.Pendiente => "PENDIENTE",
        EstadoCita.Confirmada => "CONFIRMADA",
        EstadoCita.EnEspera => "EN_ESPERA",
        EstadoCita.EnAtencion => "EN_ATENCION",
        EstadoCita.Finalizada => "FINALIZADA",
        EstadoCita.Cancelada => "CANCELADA",
        EstadoCita.NoAsistio => "NO_ASISTIO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "EstadoCita no soportado.")
    };

    public static EstadoCita ParseEstadoCita(string dbValue) => dbValue switch
    {
        "PENDIENTE" => EstadoCita.Pendiente,
        "CONFIRMADA" => EstadoCita.Confirmada,
        "EN_ESPERA" => EstadoCita.EnEspera,
        "EN_ATENCION" => EstadoCita.EnAtencion,
        "FINALIZADA" => EstadoCita.Finalizada,
        "CANCELADA" => EstadoCita.Cancelada,
        "NO_ASISTIO" => EstadoCita.NoAsistio,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de EstadoCita inválido.")
    };

    public static string ToDbValue(this TipoDiagnostico value) => value switch
    {
        TipoDiagnostico.Presuntivo => "PRESUNTIVO",
        TipoDiagnostico.Definitivo => "DEFINITIVO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "TipoDiagnostico no soportado.")
    };

    public static TipoDiagnostico ParseTipoDiagnostico(string dbValue) => dbValue switch
    {
        "PRESUNTIVO" => TipoDiagnostico.Presuntivo,
        "DEFINITIVO" => TipoDiagnostico.Definitivo,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de TipoDiagnostico inválido.")
    };

    public static string ToDbValue(this SeveridadDiagnostico value) => value switch
    {
        SeveridadDiagnostico.Leve => "LEVE",
        SeveridadDiagnostico.Moderado => "MODERADO",
        SeveridadDiagnostico.Grave => "GRAVE",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "SeveridadDiagnostico no soportado.")
    };

    public static SeveridadDiagnostico ParseSeveridadDiagnostico(string dbValue) => dbValue switch
    {
        "LEVE" => SeveridadDiagnostico.Leve,
        "MODERADO" => SeveridadDiagnostico.Moderado,
        "GRAVE" => SeveridadDiagnostico.Grave,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de SeveridadDiagnostico inválido.")
    };

    public static string ToDbValue(this EstadoPlanTratamiento value) => value switch
    {
        EstadoPlanTratamiento.Planificado => "PLANIFICADO",
        EstadoPlanTratamiento.EnProgreso => "EN_PROGRESO",
        EstadoPlanTratamiento.Completado => "COMPLETADO",
        EstadoPlanTratamiento.Suspendido => "SUSPENDIDO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "EstadoPlanTratamiento no soportado.")
    };

    public static EstadoPlanTratamiento ParseEstadoPlanTratamiento(string dbValue) => dbValue switch
    {
        "PLANIFICADO" => EstadoPlanTratamiento.Planificado,
        "EN_PROGRESO" => EstadoPlanTratamiento.EnProgreso,
        "COMPLETADO" => EstadoPlanTratamiento.Completado,
        "SUSPENDIDO" => EstadoPlanTratamiento.Suspendido,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de EstadoPlanTratamiento inválido.")
    };

    public static string ToDbValue(this EstadoProcedimiento value) => value switch
    {
        EstadoProcedimiento.Planificado => "PLANIFICADO",
        EstadoProcedimiento.Realizado => "REALIZADO",
        EstadoProcedimiento.Cancelado => "CANCELADO",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "EstadoProcedimiento no soportado.")
    };

    public static EstadoProcedimiento ParseEstadoProcedimiento(string dbValue) => dbValue switch
    {
        "PLANIFICADO" => EstadoProcedimiento.Planificado,
        "REALIZADO" => EstadoProcedimiento.Realizado,
        "CANCELADO" => EstadoProcedimiento.Cancelado,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de EstadoProcedimiento inválido.")
    };

    public static string ToDbValue(this EstadoCuentaCobro value) => value switch
    {
        EstadoCuentaCobro.Pendiente => "PENDIENTE",
        EstadoCuentaCobro.Parcial => "PARCIAL",
        EstadoCuentaCobro.Pagada => "PAGADA",
        EstadoCuentaCobro.Anulada => "ANULADA",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "EstadoCuentaCobro no soportado.")
    };

    public static EstadoCuentaCobro ParseEstadoCuentaCobro(string dbValue) => dbValue switch
    {
        "PENDIENTE" => EstadoCuentaCobro.Pendiente,
        "PARCIAL" => EstadoCuentaCobro.Parcial,
        "PAGADA" => EstadoCuentaCobro.Pagada,
        "ANULADA" => EstadoCuentaCobro.Anulada,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de EstadoCuentaCobro inválido.")
    };

    public static string ToDbValue(this MetodoPago value) => value switch
    {
        MetodoPago.Efectivo => "EFECTIVO",
        MetodoPago.Qr => "QR",
        MetodoPago.Transferencia => "TRANSFERENCIA",
        MetodoPago.Tarjeta => "TARJETA",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "MetodoPago no soportado.")
    };

    public static MetodoPago ParseMetodoPago(string dbValue) => dbValue switch
    {
        "EFECTIVO" => MetodoPago.Efectivo,
        "QR" => MetodoPago.Qr,
        "TRANSFERENCIA" => MetodoPago.Transferencia,
        "TARJETA" => MetodoPago.Tarjeta,
        _ => throw new ArgumentOutOfRangeException(nameof(dbValue), dbValue, "Valor de MetodoPago inválido.")
    };
}
