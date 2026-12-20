using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Application.Common;

public sealed record ActorContexto(
    Guid UsuarioId,
    string RolActivo,
    string? IpOrigen = null,
    string? UserAgent = null,
    Guid? CorrelacionId = null)
{
    public bool EsPaciente => string.Equals(RolActivo, RolCodigo.Paciente.ToDbValue(), StringComparison.Ordinal);
    public bool EsSecretaria => string.Equals(RolActivo, RolCodigo.Secretaria.ToDbValue(), StringComparison.Ordinal);
    public bool EsOdontologo => string.Equals(RolActivo, RolCodigo.Odontologo.ToDbValue(), StringComparison.Ordinal);
    public bool EsAdministrador => string.Equals(RolActivo, RolCodigo.Administrador.ToDbValue(), StringComparison.Ordinal);

    public AuditContext ToAuditContext() => new(
        UsuarioId: UsuarioId,
        RolActivo: RolActivo,
        IpOrigen: IpOrigen,
        UserAgent: UserAgent,
        CorrelacionId: CorrelacionId ?? Guid.NewGuid());
}
