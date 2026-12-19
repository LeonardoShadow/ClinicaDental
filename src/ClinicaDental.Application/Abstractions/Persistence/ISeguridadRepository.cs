using ClinicaDental.Domain.Entities.Seguridad;

namespace ClinicaDental.Application.Abstractions.Persistence;

public interface ISeguridadRepository
{
    Task<IReadOnlyList<Rol>> GetRolesActivosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Permiso>> GetPermisosActivosAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Permiso>> GetPermisosPorRolAsync(short rolId, CancellationToken cancellationToken = default);
    Task<CuentaUsuario?> GetCuentaByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<CuentaUsuario?> GetCuentaByIdAsync(Guid usuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CuentaUsuario>> GetCuentasActivasAsync(CancellationToken cancellationToken = default);
    Task<CuentaUsuario> AddCuentaAsync(CuentaUsuario cuenta, CancellationToken cancellationToken = default);
    Task UpdateCuentaAsync(CuentaUsuario cuenta, CancellationToken cancellationToken = default);
    Task AssignRolAsync(UsuarioRol usuarioRol, CancellationToken cancellationToken = default);
    Task AddRolPermisoAsync(RolPermiso rolPermiso, CancellationToken cancellationToken = default);
    Task<BitacoraAuditoria> AddAuditoriaAsync(BitacoraAuditoria registro, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BitacoraAuditoria>> GetAuditoriaRecienteAsync(
        int limite = 100,
        string? esquemaOrigen = null,
        CancellationToken cancellationToken = default);
}
