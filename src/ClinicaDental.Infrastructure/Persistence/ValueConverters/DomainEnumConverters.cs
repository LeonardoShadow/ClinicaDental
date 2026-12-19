using ClinicaDental.Domain.Enums;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicaDental.Infrastructure.Persistence.ValueConverters;

internal static class DomainEnumConverters
{
    public static ValueConverter<RolCodigo, string> RolCodigo { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseRolCodigo(v));

    public static ValueConverter<ModuloPermiso, string> ModuloPermiso { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseModuloPermiso(v));

    public static ValueConverter<AccionAuditoria, string> AccionAuditoria { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseAccionAuditoria(v));

    public static ValueConverter<AreaAtencion, string> AreaAtencion { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseAreaAtencion(v));

    public static ValueConverter<TipoBloqueo, string> TipoBloqueo { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseTipoBloqueo(v));

    public static ValueConverter<SexoPaciente, string> SexoPaciente { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseSexoPaciente(v));

    public static ValueConverter<ParentescoTutor, string> ParentescoTutor { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseParentescoTutor(v));

    public static ValueConverter<CanalReserva, string> CanalReserva { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseCanalReserva(v));

    public static ValueConverter<EstadoCita, string> EstadoCita { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseEstadoCita(v));

    public static ValueConverter<TipoDiagnostico, string> TipoDiagnostico { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseTipoDiagnostico(v));

    public static ValueConverter<SeveridadDiagnostico, string> SeveridadDiagnostico { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseSeveridadDiagnostico(v));

    public static ValueConverter<EstadoPlanTratamiento, string> EstadoPlanTratamiento { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseEstadoPlanTratamiento(v));

    public static ValueConverter<EstadoProcedimiento, string> EstadoProcedimiento { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseEstadoProcedimiento(v));

    public static ValueConverter<EstadoCuentaCobro, string> EstadoCuentaCobro { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseEstadoCuentaCobro(v));

    public static ValueConverter<MetodoPago, string> MetodoPago { get; } =
        new(v => v.ToDbValue(), v => DomainEnumExtensions.ParseMetodoPago(v));
}
