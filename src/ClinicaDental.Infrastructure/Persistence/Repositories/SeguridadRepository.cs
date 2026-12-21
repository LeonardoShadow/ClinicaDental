using System.Diagnostics.CodeAnalysis;
using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ClinicaDental.Infrastructure.Persistence.Repositories;

internal sealed class SeguridadRepository : RepositoryBase, ISeguridadRepository
{
    public SeguridadRepository(IDbContextFactory<AppDbContext> contextFactory)
        : base(contextFactory)
    {
    }

    internal SeguridadRepository(AppDbContext sharedContext)
        : base(sharedContext)
    {
    }

    public Task<IReadOnlyList<Rol>> GetRolesActivosAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Rol>>(async context =>
            await context.Roles
                .AsNoTracking()
                .Where(r => r.Activo)
                .OrderBy(r => r.Id)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<Permiso>> GetPermisosActivosAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Permiso>>(async context =>
            await context.Permisos
                .AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Id)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<Permiso>> GetPermisosPorRolAsync(short rolId, CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<Permiso>>(async context =>
            await context.RolPermisos
                .AsNoTracking()
                .Where(rp => rp.RolId == rolId && rp.Permiso != null && rp.Permiso.Activo)
                .Select(rp => rp.Permiso!)
                .OrderBy(p => p.Id)
                .ToListAsync(cancellationToken), cancellationToken);

    [SuppressMessage("Globalization", "CA1304:Specify CultureInfo", Justification = "Traducido por Npgsql EF Core a lower(email) para utilizar el índice único uq_cuentas_usuario_email.")]
    [SuppressMessage("Globalization", "CA1311:Specify a culture or use an invariant version", Justification = "Traducido por Npgsql EF Core a lower(email) en PostgreSQL.")]
    [SuppressMessage(
        "Performance",
        "CA1862:Use the 'StringComparison' method overloads to perform case-insensitive string comparisons",
        Justification = "Traducido por Npgsql EF Core a lower(email) para utilizar el índice único uq_cuentas_usuario_email.")]
    public Task<CuentaUsuario?> GetCuentaByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        string normalized = email.Trim().ToLowerInvariant();

        return ExecuteAsync(async context =>
            await context.CuentasUsuario
                .AsNoTracking()
                .Include(u => u.UsuarioRoles)
                    .ThenInclude(ur => ur.Rol)
                .FirstOrDefaultAsync(
                    u => u.DeletedAt == null && u.Email.ToLower() == normalized,
                    cancellationToken), cancellationToken);
    }

    public Task<CuentaUsuario?> GetCuentaByIdAsync(Guid usuarioId, CancellationToken cancellationToken = default) =>
        ExecuteAsync(async context =>
            await context.CuentasUsuario
                .AsNoTracking()
                .Include(u => u.UsuarioRoles)
                    .ThenInclude(ur => ur.Rol)
                .FirstOrDefaultAsync(
                    u => u.Id == usuarioId && u.DeletedAt == null,
                    cancellationToken), cancellationToken);

    public Task<IReadOnlyList<CuentaUsuario>> GetCuentasActivasAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<IReadOnlyList<CuentaUsuario>>(async context =>
            await context.CuentasUsuario
                .AsNoTracking()
                .Include(u => u.UsuarioRoles)
                    .ThenInclude(ur => ur.Rol)
                .Where(u => u.DeletedAt == null)
                .OrderBy(u => u.NombreMostrar)
                .ToListAsync(cancellationToken), cancellationToken);

    public Task<CuentaUsuario> AddCuentaAsync(CuentaUsuario cuenta, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cuenta);

        return ExecuteAsync(async context =>
        {
            context.CuentasUsuario.Add(cuenta);
            await context.SaveChangesAsync(cancellationToken);
            return cuenta;
        }, cancellationToken);
    }

    public Task UpdateCuentaAsync(CuentaUsuario cuenta, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cuenta);

        return ExecuteAsync(async context =>
        {
            CuentaUsuario? tracked = await context.CuentasUsuario
                .FirstOrDefaultAsync(u => u.Id == cuenta.Id && u.DeletedAt == null, cancellationToken);

            if (tracked is null)
            {
                throw new RecursoNoEncontradoException($"No se encontró la cuenta de usuario '{cuenta.Id}'.");
            }

            tracked.Email = cuenta.Email;
            tracked.PasswordHash = cuenta.PasswordHash;
            tracked.NombreMostrar = cuenta.NombreMostrar;
            tracked.Telefono = cuenta.Telefono;
            tracked.IdiomaPreferido = cuenta.IdiomaPreferido;
            tracked.EmailVerificado = cuenta.EmailVerificado;
            tracked.DebeCambiarPassword = cuenta.DebeCambiarPassword;
            tracked.Activo = cuenta.Activo;
            tracked.IntentosFallidos = cuenta.IntentosFallidos;
            tracked.BloqueadoHasta = cuenta.BloqueadoHasta;
            tracked.UltimoAccesoEn = cuenta.UltimoAccesoEn;
            tracked.UpdatedBy = cuenta.UpdatedBy;
            tracked.DeletedAt = cuenta.DeletedAt;

            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(tracked).ReloadAsync(cancellationToken);
            cuenta.UpdatedAt = tracked.UpdatedAt;
        }, cancellationToken);
    }

    public Task AssignRolAsync(UsuarioRol usuarioRol, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(usuarioRol);

        return ExecuteAsync(async context =>
        {
            context.UsuarioRoles.Add(usuarioRol);
            await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public Task AddRolPermisoAsync(RolPermiso rolPermiso, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rolPermiso);

        return ExecuteAsync(async context =>
        {
            context.RolPermisos.Add(rolPermiso);
            await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public Task<BitacoraAuditoria> AddAuditoriaAsync(BitacoraAuditoria registro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registro);

        return ExecuteAsync(async context =>
        {
            context.BitacoraAuditorias.Add(registro);
            await context.SaveChangesAsync(cancellationToken);
            return registro;
        }, cancellationToken);
    }

    public Task<IReadOnlyList<BitacoraAuditoria>> GetAuditoriaRecienteAsync(
        int limite = 100,
        string? esquemaOrigen = null,
        CancellationToken cancellationToken = default)
    {
        int safeLimit = Math.Clamp(limite, 1, 500);

        return ExecuteAsync<IReadOnlyList<BitacoraAuditoria>>(async context =>
        {
            IQueryable<BitacoraAuditoria> query = context.BitacoraAuditorias
                .AsNoTracking()
                .Include(a => a.Usuario);

            if (!string.IsNullOrWhiteSpace(esquemaOrigen))
            {
                string esquema = esquemaOrigen.Trim().ToLowerInvariant();
                query = query.Where(a => a.EsquemaOrigen == esquema);
            }

            return await query
                .OrderByDescending(a => a.OcurridoEn)
                .ThenByDescending(a => a.Id)
                .Take(safeLimit)
                .ToListAsync(cancellationToken);
        }, cancellationToken);
    }
}
