using System.Globalization;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Domain.Entities.Seguridad;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Pages.Admin;

public partial class Auditoria : ComponentBase
{
    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IAdminService AdminService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected string? ErrorMessage { get; private set; }

    protected string SelectedEsquema { get; private set; } = string.Empty;
    protected int SelectedLimite { get; private set; } = 100;
    protected string SearchTerm { get; set; } = string.Empty;

    protected IReadOnlyList<BitacoraAuditoria> Registros { get; private set; } = [];

    private ActorContexto? _actor;

    protected IReadOnlyList<BitacoraAuditoria> FilteredRegistros
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SearchTerm))
            {
                return Registros;
            }

            string term = SearchTerm.Trim();
            return Registros
                .Where(r =>
                    r.Entidad.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || r.EsquemaOrigen.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || r.Accion.ToDbValue().Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (r.Descripcion?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (r.RolActivo?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (r.Usuario?.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (r.Usuario?.NombreMostrar.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }
    }

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState state = await AuthenticationStateTask;
            _actor = state.User.ToActorContexto();
        }

        await LoadAuditAsync();
    }

    protected async Task LoadAuditAsync()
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
            string? esquema = string.IsNullOrWhiteSpace(SelectedEsquema) ? null : SelectedEsquema;
            Registros = await AdminService.ObtenerBitacoraAuditoriaAsync(SelectedLimite, esquema, _actor);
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

    protected async Task OnSchemaChangedAsync(ChangeEventArgs e)
    {
        SelectedEsquema = e.Value?.ToString() ?? string.Empty;
        await LoadAuditAsync();
    }

    protected async Task OnLimitChangedAsync(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int limit))
        {
            SelectedLimite = Math.Clamp(limit, 10, 500);
            await LoadAuditAsync();
        }
    }

    protected static string GetActionBadgeCss(AccionAuditoria accion) => accion switch
    {
        AccionAuditoria.LoginOk or AccionAuditoria.Insert => "cd-badge-success",
        AccionAuditoria.LoginFail or AccionAuditoria.SoftDelete or AccionAuditoria.Anulacion => "cd-badge-danger",
        AccionAuditoria.AccesoClinico => "cd-badge-info",
        _ => "cd-badge-warning"
    };
}
