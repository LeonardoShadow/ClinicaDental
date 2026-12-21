using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Web.Resources;
using ClinicaDental.Web.Security;
using ClinicaDental.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Localization;
using PacienteEntity = ClinicaDental.Domain.Entities.Operacion.Paciente;

namespace ClinicaDental.Web.Components.Pages.Secretaria;

public partial class CobrosPagos : ComponentBase
{
    protected sealed class AccountItemRowModel
    {
        public Guid ServicioId { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public int Cantidad { get; set; } = 1;
        public decimal PrecioUnitario { get; set; }
    }

    [CascadingParameter]
    private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    [SupplyParameterFromQuery(Name = "pacienteId")]
    public Guid? QueryPacienteId { get; set; }

    [SupplyParameterFromQuery(Name = "citaId")]
    public Guid? QueryCitaId { get; set; }

    [Inject]
    private IStringLocalizer<SharedResource> Localizer { get; set; } = default!;

    [Inject]
    private IPagoService PagoService { get; set; } = default!;

    [Inject]
    private IPacienteService PacienteService { get; set; } = default!;

    [Inject]
    private IPortalPublicoService PortalPublicoService { get; set; } = default!;

    [Inject]
    private ToastService ToastService { get; set; } = default!;

    protected bool IsLoading { get; private set; } = true;
    protected bool IsProcessing { get; private set; }
    protected string? ErrorMessage { get; private set; }

    protected string PatientSearchTerm { get; set; } = string.Empty;
    protected IReadOnlyList<PacienteEntity> FoundPatients { get; private set; } = [];
    protected IReadOnlyList<PacienteEntity> AllSelectablePatients { get; private set; } = [];
    protected PacienteEntity? FilteredPatient { get; private set; }
    protected IReadOnlyList<ServicioOdontologico> Servicios { get; private set; } = [];

    protected IReadOnlyList<CuentaCobro> Cuentas { get; private set; } = [];
    protected CuentaCobro? SelectedCuenta { get; private set; }

    protected bool IsCreatePanelOpen { get; private set; }
    protected Guid NewAccountPacienteId { get; set; }
    protected string NewAccountObservaciones { get; set; } = string.Empty;
    protected TipoDescuento NewAccountDiscountType { get; set; } = TipoDescuento.Ninguno;
    protected decimal NewAccountDiscountValue { get; set; }
    protected string NewAccountDiscountReason { get; set; } = string.Empty;
    protected List<AccountItemRowModel> NewAccountItems { get; } = [new()];

    protected decimal PagoMonto { get; set; }
    protected MetodoPago PagoMetodo { get; set; } = MetodoPago.Efectivo;
    protected string PagoReferencia { get; set; } = string.Empty;

    protected ComprobanteInternoDto? ActiveReceipt { get; private set; }
    protected Pago? VoidingPago { get; private set; }

    private ActorContexto? _actor;

    protected decimal EstimatedNewSubtotal =>
        NewAccountItems.Sum(i => Math.Max(0, i.Cantidad) * Math.Max(0m, i.PrecioUnitario));

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationStateTask is not null)
        {
            AuthenticationState authState = await AuthenticationStateTask;
            _actor = authState.User.ToActorContexto();
        }

        string? initError = null;
        try
        {
            Servicios = await PortalPublicoService.ObtenerServiciosPublicosAsync();
        }
        catch (DomainException ex)
        {
            initError = ex.Message;
        }

        if (_actor is not null)
        {
            try
            {
                AllSelectablePatients = await PacienteService.BuscarPacientesAsync(null, null, 50, _actor);
            }
            catch (DomainException ex)
            {
                initError ??= ex.Message;
            }
        }

        if (QueryPacienteId.HasValue && _actor is not null)
        {
            try
            {
                FilteredPatient = await PacienteService.ObtenerPacienteAutorizadoAsync(QueryPacienteId.Value, _actor);
                NewAccountPacienteId = FilteredPatient.Id;
                await LoadPatientAccountsAsync(FilteredPatient.Id);
                ErrorMessage ??= initError;
                return;
            }
            catch (DomainException ex)
            {
                initError ??= ex.Message;
            }
        }

        await LoadPendingAccountsAsync();
        ErrorMessage ??= initError;
    }

    protected async Task LoadPendingAccountsAsync()
    {
        if (_actor is null)
        {
            Cuentas = [];
            IsLoading = false;
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Cuentas = await PagoService.ObtenerCuentasConSaldoPendienteAsync(_actor);
            if (SelectedCuenta is not null)
            {
                await RefreshSelectedAccountAsync(SelectedCuenta.Id);
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            Cuentas = [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    protected async Task SearchPatientsAsync()
    {
        if (_actor is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            FoundPatients = await PacienteService.BuscarPacientesAsync(
                string.IsNullOrWhiteSpace(PatientSearchTerm) ? null : PatientSearchTerm.Trim(),
                soloMenores: null,
                limite: 15,
                _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    protected async Task SelectFilterPatientAsync(PacienteEntity paciente)
    {
        FilteredPatient = paciente;
        FoundPatients = [];
        NewAccountPacienteId = paciente.Id;
        await LoadPatientAccountsAsync(paciente.Id);
    }

    protected async Task ClearPatientFilterAsync()
    {
        FilteredPatient = null;
        SelectedCuenta = null;
        NewAccountPacienteId = Guid.Empty;
        await LoadPendingAccountsAsync();
    }

    protected async Task SelectCuentaAsync(Guid cuentaId)
    {
        ErrorMessage = null;
        await RefreshSelectedAccountAsync(cuentaId);
    }

    protected void ToggleCreatePanel()
    {
        IsCreatePanelOpen = !IsCreatePanelOpen;
        if (IsCreatePanelOpen && NewAccountItems.Count == 0)
        {
            NewAccountItems.Add(new AccountItemRowModel());
        }
    }

    protected void AddItemRow() => NewAccountItems.Add(new AccountItemRowModel());

    protected void RemoveItemRow(int index)
    {
        if (index >= 0 && index < NewAccountItems.Count)
        {
            NewAccountItems.RemoveAt(index);
        }
    }

    protected void HandleItemServiceChanged(int index, ChangeEventArgs args)
    {
        if (index < 0 || index >= NewAccountItems.Count)
        {
            return;
        }

        if (!Guid.TryParse(args.Value?.ToString(), out Guid servicioId))
        {
            NewAccountItems[index].ServicioId = Guid.Empty;
            return;
        }

        NewAccountItems[index].ServicioId = servicioId;
        ServicioOdontologico? srv = Servicios.FirstOrDefault(s => s.Id == servicioId);
        if (srv is not null)
        {
            NewAccountItems[index].Descripcion = srv.Nombre;
            NewAccountItems[index].PrecioUnitario = srv.PrecioReferencial;
        }
    }

    protected async Task CreateAccountAsync()
    {
        if (_actor is null)
        {
            return;
        }

        if (NewAccountPacienteId == Guid.Empty)
        {
            ErrorMessage = Localizer["Billing_SelectPatientRequired"];
            return;
        }

        List<CuentaDetalleInputDto> detalles = NewAccountItems
            .Where(i => i.ServicioId != Guid.Empty && i.Cantidad > 0)
            .Select(i => new CuentaDetalleInputDto(
                ServicioId: i.ServicioId,
                DescripcionItem: string.IsNullOrWhiteSpace(i.Descripcion) ? Localizer["Sec_Reception_Service"] : i.Descripcion.Trim(),
                Cantidad: i.Cantidad,
                PrecioUnitario: i.PrecioUnitario))
            .ToList();

        if (detalles.Count == 0)
        {
            ErrorMessage = Localizer["Billing_ItemsRequired"];
            return;
        }

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            CuentaCobro created = await PagoService.CrearCuentaCobroAsync(
                new CrearCuentaCobroRequest(
                    PacienteId: NewAccountPacienteId,
                    Detalles: detalles,
                    CitaId: QueryCitaId,
                    TipoDescuento: NewAccountDiscountType,
                    ValorDescuento: NewAccountDiscountValue,
                    MotivoDescuento: string.IsNullOrWhiteSpace(NewAccountDiscountReason) ? null : NewAccountDiscountReason.Trim(),
                    Observaciones: string.IsNullOrWhiteSpace(NewAccountObservaciones) ? null : NewAccountObservaciones.Trim()),
                _actor);

            IsCreatePanelOpen = false;
            NewAccountItems.Clear();
            NewAccountItems.Add(new AccountItemRowModel());
            NewAccountDiscountType = TipoDescuento.Ninguno;
            NewAccountDiscountValue = 0m;
            NewAccountDiscountReason = string.Empty;
            NewAccountObservaciones = string.Empty;

            ToastService.ShowSuccess(Localizer["Billing_Title"], Localizer["Billing_AccountCreated"]);

            if (FilteredPatient is not null)
            {
                await LoadPatientAccountsAsync(FilteredPatient.Id);
            }
            else
            {
                await LoadPendingAccountsAsync();
            }

            await RefreshSelectedAccountAsync(created.Id);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected async Task RegisterPaymentAsync()
    {
        if (_actor is null || SelectedCuenta is null)
        {
            return;
        }

        if (PagoMonto <= 0m)
        {
            ErrorMessage = Localizer["Billing_AmountPositiveRequired"];
            return;
        }

        Guid cuentaId = SelectedCuenta.Id;
        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            PagoRegistradoDto result = await PagoService.RegistrarPagoAsync(
                new RegistrarPagoRequest(
                    CuentaCobroId: cuentaId,
                    Monto: PagoMonto,
                    MetodoPago: PagoMetodo,
                    ReferenciaOperacion: string.IsNullOrWhiteSpace(PagoReferencia) ? null : PagoReferencia.Trim()),
                _actor);

            ActiveReceipt = result.Comprobante;
            PagoReferencia = string.Empty;
            ToastService.ShowSuccess(Localizer["Billing_Title"], Localizer["Billing_PaymentSuccess"]);

            await RefreshSelectedAccountAsync(cuentaId);
            if (FilteredPatient is not null)
            {
                await LoadPatientAccountsAsync(FilteredPatient.Id);
            }
            else
            {
                await LoadPendingAccountsAsync();
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            ToastService.ShowError(Localizer["Billing_Title"], ex.Message);
        }
        finally
        {
            IsProcessing = false;
        }
    }

    protected void OpenReceiptForPago(Pago pago)
    {
        if (SelectedCuenta is null)
        {
            return;
        }

        ActiveReceipt = new ComprobanteInternoDto(
            NumeroComprobante: pago.NumeroComprobante,
            NumeroCuenta: SelectedCuenta.NumeroCuenta,
            NombrePaciente: SelectedCuenta.Paciente?.NombreCompleto ?? Localizer["Common_NotAvailable"],
            MontoPagado: pago.Monto,
            Moneda: pago.Moneda,
            MetodoPago: pago.MetodoPago,
            FechaPago: pago.FechaPago,
            TotalCuentaNeto: SelectedCuenta.TotalNeto,
            TotalPagadoAcumulado: SelectedCuenta.TotalPagado,
            SaldoPendienteActual: SelectedCuenta.SaldoPendiente,
            ReferenciaOperacion: pago.ReferenciaOperacion);
    }

    protected void CloseReceiptModal() => ActiveReceipt = null;

    protected void RequestVoidPayment(Pago pago)
    {
        ErrorMessage = null;
        VoidingPago = pago;
    }

    protected void CloseVoidModal() => VoidingPago = null;

    protected async Task ConfirmVoidPaymentAsync()
    {
        if (_actor is null || SelectedCuenta is null || VoidingPago is null)
        {
            return;
        }

        Guid cuentaId = SelectedCuenta.Id;
        Pago target = VoidingPago;
        VoidingPago = null;
        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            await PagoService.AnularPagoAsync(
                cuentaId,
                target.Id,
                Localizer["Billing_DefaultVoidReason"],
                _actor);

            ToastService.ShowSuccess(Localizer["Billing_Title"], Localizer["Billing_PaymentVoidedSuccess"]);
            await RefreshSelectedAccountAsync(cuentaId);
            if (FilteredPatient is not null)
            {
                await LoadPatientAccountsAsync(FilteredPatient.Id);
            }
            else
            {
                await LoadPendingAccountsAsync();
            }
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsProcessing = false;
        }
    }

    private async Task LoadPatientAccountsAsync(Guid pacienteId)
    {
        if (_actor is null)
        {
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Cuentas = await PagoService.ObtenerCuentasPorPacienteAsync(pacienteId, _actor);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            Cuentas = [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RefreshSelectedAccountAsync(Guid cuentaId)
    {
        if (_actor is null)
        {
            return;
        }

        try
        {
            SelectedCuenta = await PagoService.ObtenerCuentaPorIdAsync(cuentaId, _actor);
            PagoMonto = SelectedCuenta.SaldoPendiente > 0m ? SelectedCuenta.SaldoPendiente : 0m;
        }
        catch (DomainException ex)
        {
            SelectedCuenta = null;
            PagoMonto = 0m;
            ErrorMessage = ex.Message;
        }
    }
}
