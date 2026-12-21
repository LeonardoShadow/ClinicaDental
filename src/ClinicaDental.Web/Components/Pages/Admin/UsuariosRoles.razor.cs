using System.Globalization;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class UsuariosRoles : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IAdminService AdminService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string SearchTerm { get; set; } = string.Empty;

    protected IReadOnlyList<CuentaUsuario> Usuarios { get; private set; } = [];
    protected IReadOnlyList<Rol> Roles { get; private set; } = [];
    protected IReadOnlyList<Permiso> Permisos { get; private set; } = [];
    protected IReadOnlyList<Permiso> PermisosDelRolSeleccionado { get; private set; } = [];

    protected short SelectedRolId { get; private set; }
    protected short SelectedPermisoId { get; set; }

    protected CuentaUsuario? PendingToggleUser { get; private set; }

    private readonly Dictionary<Guid, short> _pendingRoleByUser = [];
    private ActorContexto? _actor;

    protected IReadOnlyList<CuentaUsuario> FilteredUsuarios =>
        string.IsNullOrWhiteSpace(SearchTerm)
            ? Usuarios
            : Usuarios
                .Where(u =>
                    u.NombreMostrar.Contains(SearchTerm.Trim(), StringComparison.OrdinalIgnoreCase)
                    || u.Email.Contains(SearchTerm.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

    protected string ConfirmToggleMessage =>
        PendingToggleUser is null
            ? string.Empty
            : PendingToggleUser.Activo
                ? string.Format(CultureInfo.CurrentCulture, Localizer["Admin_Users_ConfirmDeactivateMsg"], PendingToggleUser.Email)
                : string.Format(CultureInfo.CurrentCulture, Localizer["Admin_Users_ConfirmActivateMsg"], PendingToggleUser.Email);

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
        }

        await LoadDataAsync();
    }

    protected async Task LoadDataAsync()
    {
        if (_actor is null)
        {
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Usuarios = await AdminService.ObtenerUsuariosAsync(_actor);
            Roles = await AdminService.ObtenerRolesAsync(_actor);
            Permisos = await AdminService.ObtenerPermisosAsync(_actor);

            if (SelectedRolId <= 0 && Roles.Count > 0)
            {
                SelectedRolId = Roles[0].Id;
            }

            if (SelectedRolId > 0)
            {
                PermisosDelRolSeleccionado = await AdminService.ObtenerPermisosPorRolAsync(SelectedRolId, _actor);
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected bool IsCurrentUser(Guid usuarioId) => _actor is not null && _actor.UsuarioId == usuarioId;

    protected string GetSelectedRoleForUser(Guid usuarioId) =>
        _pendingRoleByUser.TryGetValue(usuarioId, out short rolId) && rolId > 0
            ? rolId.ToString(CultureInfo.InvariantCulture)
            : string.Empty;

    protected bool HasSelectedRoleForUser(Guid usuarioId) =>
        _pendingRoleByUser.TryGetValue(usuarioId, out short rolId) && rolId > 0;

    protected void OnUserRoleSelectionChanged(Guid usuarioId, ChangeEventArgs e)
    {
        if (short.TryParse(e.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out short rolId) && rolId > 0)
        {
            _pendingRoleByUser[usuarioId] = rolId;
        }
        else
        {
            _pendingRoleByUser.Remove(usuarioId);
        }
    }

    protected async Task AssignRoleAsync(Guid usuarioId)
    {
        if (_actor is null || !_pendingRoleByUser.TryGetValue(usuarioId, out short rolId) || rolId <= 0)
        {
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.AsignarRolAUsuarioAsync(usuarioId, rolId, _actor);
            _pendingRoleByUser.Remove(usuarioId);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Users_RoleAssignedSuccess"]);
            await LoadDataAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Common_Error"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected void PromptToggleUserStatus(CuentaUsuario usuario)
    {
        PendingToggleUser = usuario;
    }

    protected void CancelToggleUserStatus()
    {
        PendingToggleUser = null;
    }

    protected async Task ConfirmToggleUserStatusAsync()
    {
        if (_actor is null || PendingToggleUser is null)
        {
            return;
        }

        CuentaUsuario target = PendingToggleUser;
        PendingToggleUser = null;
        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.CambiarEstadoUsuarioAsync(target.Id, !target.Activo, _actor);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Users_StatusUpdatedSuccess"]);
            await LoadDataAsync();
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Common_Error"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected async Task OnSelectedRolChangedAsync(ChangeEventArgs e)
    {
        if (_actor is null)
        {
            return;
        }

        if (!short.TryParse(e.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out short rolId) || rolId <= 0)
        {
            return;
        }

        SelectedRolId = rolId;
        ErrorMessage = null;

        try
        {
            PermisosDelRolSeleccionado = await AdminService.ObtenerPermisosPorRolAsync(SelectedRolId, _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    protected async Task AssignPermissionToRoleAsync()
    {
        if (_actor is null || SelectedRolId <= 0 || SelectedPermisoId <= 0)
        {
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await AdminService.AsignarPermisoARolAsync(SelectedRolId, SelectedPermisoId, _actor);
            ToastService.ShowSuccess(Localizer["Common_Success"], Localizer["Admin_Rbac_PermissionAssignedSuccess"]);
            SelectedPermisoId = 0;
            PermisosDelRolSeleccionado = await AdminService.ObtenerPermisosPorRolAsync(SelectedRolId, _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Common_Error"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected static string GetRoleBadgeCss(RolCodigo rol) => rol switch
    {
        RolCodigo.Administrador => "cd-badge-success",
        RolCodigo.Odontologo => "cd-badge-info",
        RolCodigo.Secretaria => "cd-badge-warning",
        _ => "cd-badge-neutral"
    };
}
