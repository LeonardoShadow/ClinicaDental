using ClinicaDental.Domain.Enums;
using ClinicaDental.Web.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ClinicaDental.Web.Components.Common;

public partial class StatusBadge : ComponentBase
{
    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Parameter]
    public EstadoCita? EstadoCita { get; set; }

    [Parameter]
    public EstadoCuentaCobro? EstadoCuenta { get; set; }

    [Parameter]
    public AreaAtencion? AreaAtencion { get; set; }

    [Parameter]
    public string? CustomLabel { get; set; }

    [Parameter]
    public string? CustomVariant { get; set; }

    protected string ResolvedLabel
    {
        get
        {
            if (EstadoCita.HasValue)
            {
                return Localizer[$"Status_Cita_{EstadoCita.Value.ToDbValue()}"];
            }

            if (EstadoCuenta.HasValue)
            {
                return Localizer[$"Status_Cuenta_{EstadoCuenta.Value.ToDbValue()}"];
            }

            if (AreaAtencion.HasValue)
            {
                return Localizer[$"Area_{AreaAtencion.Value.ToDbValue()}"];
            }

            return CustomLabel ?? string.Empty;
        }
    }

    protected string VariantCssClass
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(CustomVariant))
            {
                return $"cd-badge-{CustomVariant.Trim().ToLowerInvariant()}";
            }

            if (EstadoCita.HasValue)
            {
                return EstadoCita.Value switch
                {
                    Domain.Enums.EstadoCita.Confirmada or Domain.Enums.EstadoCita.Finalizada => "cd-badge-success",
                    Domain.Enums.EstadoCita.Pendiente or Domain.Enums.EstadoCita.EnEspera => "cd-badge-warning",
                    Domain.Enums.EstadoCita.EnAtencion => "cd-badge-info",
                    Domain.Enums.EstadoCita.Cancelada or Domain.Enums.EstadoCita.NoAsistio => "cd-badge-danger",
                    _ => "cd-badge-neutral"
                };
            }

            if (EstadoCuenta.HasValue)
            {
                return EstadoCuenta.Value switch
                {
                    Domain.Enums.EstadoCuentaCobro.Pagada => "cd-badge-success",
                    Domain.Enums.EstadoCuentaCobro.Parcial or Domain.Enums.EstadoCuentaCobro.Pendiente => "cd-badge-warning",
                    Domain.Enums.EstadoCuentaCobro.Anulada => "cd-badge-danger",
                    _ => "cd-badge-neutral"
                };
            }

            if (AreaAtencion.HasValue)
            {
                return AreaAtencion.Value == Domain.Enums.AreaAtencion.Infantil
                    ? "cd-badge-pediatric"
                    : "cd-badge-info";
            }

            return "cd-badge-neutral";
        }
    }
}
