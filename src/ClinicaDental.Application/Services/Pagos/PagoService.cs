using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Abstractions.Services;
using ClinicaDental.Application.Common;
using ClinicaDental.Application.Patterns.Strategy;
using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.Enums;
using ClinicaDental.Domain.Exceptions;

namespace ClinicaDental.Application.Services.Pagos;

public sealed class PagoService : IPagoService
{
    private readonly IUnitOfWorkFactory _uowFactory;
    private readonly IDescuentoStrategyResolver _descuentoResolver;
    private readonly IAuditService _auditService;
    private readonly TimeProvider _timeProvider;

    public PagoService(
        IUnitOfWorkFactory uowFactory,
        IDescuentoStrategyResolver descuentoResolver,
        IAuditService auditService,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(uowFactory);
        ArgumentNullException.ThrowIfNull(descuentoResolver);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _uowFactory = uowFactory;
        _descuentoResolver = descuentoResolver;
        _auditService = auditService;
        _timeProvider = timeProvider;
    }

    public async Task<CuentaCobro> ObtenerCuentaPorIdAsync(
        Guid cuentaCobroId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cuenta = await uow.Pagos.GetCuentaByIdAsync(cuentaCobroId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cuenta de cobro no encontrada.");

        if (actor.EsPaciente)
        {
            await ValidarPropiedadPacienteAsync(uow, cuenta.PacienteId, actor.UsuarioId, cancellationToken);
        }
        else if (!actor.EsSecretaria && !actor.EsAdministrador)
        {
            throw new DomainException("ACCESO_DENEGADO", "Solo recepción, administración o el paciente titular pueden consultar esta cuenta.");
        }

        return cuenta;
    }

    public async Task<IReadOnlyList<CuentaCobro>> ObtenerCuentasPorPacienteAsync(
        Guid pacienteId,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        if (actor.EsPaciente)
        {
            await ValidarPropiedadPacienteAsync(uow, pacienteId, actor.UsuarioId, cancellationToken);
        }
        else if (!actor.EsSecretaria && !actor.EsAdministrador)
        {
            throw new DomainException("ACCESO_DENEGADO", "Rol activo no autorizado para consultar cuentas de cobro.");
        }

        return await uow.Pagos.GetCuentasPorPacienteAsync(pacienteId, cancellationToken);
    }

    public async Task<IReadOnlyList<CuentaCobro>> ObtenerCuentasConSaldoPendienteAsync(
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ValidarRolCaja(actor);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        return await uow.Pagos.GetCuentasConSaldoPendienteAsync(cancellationToken);
    }

    public async Task<CuentaCobro> CrearCuentaCobroAsync(
        CrearCuentaCobroRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);
        ValidarRolCaja(actor);

        if (request.Detalles is null || request.Detalles.Count == 0)
        {
            throw new ReglaNegocioException("La cuenta de cobro debe incluir al menos un servicio o ítem.");
        }

        decimal subtotalCalculado = 0m;
        foreach (var item in request.Detalles)
        {
            if (string.IsNullOrWhiteSpace(item.DescripcionItem))
            {
                throw new ReglaNegocioException("Cada ítem de la cuenta debe tener una descripción.");
            }

            if (item.Cantidad <= 0)
            {
                throw new ReglaNegocioException("La cantidad de cada ítem debe ser mayor a cero.");
            }

            if (item.PrecioUnitario < 0m || item.DescuentoLinea < 0m)
            {
                throw new ReglaNegocioException("RN-10: Ni el precio unitario ni el descuento por línea pueden ser negativos.");
            }

            var brutoLinea = item.Cantidad * item.PrecioUnitario;
            if (item.DescuentoLinea > brutoLinea)
            {
                throw new ReglaNegocioException("El descuento de línea no puede superar el subtotal de la línea.");
            }

            subtotalCalculado += brutoLinea - item.DescuentoLinea;
        }

        var descuentoStrategy = _descuentoResolver.Resolver(request.TipoDescuento);
        var descuento = descuentoStrategy.Calcular(subtotalCalculado, request.ValorDescuento);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);

        var cuentaFinal = await uow.ExecuteInTransactionAsync(async ct =>
        {
            var cuenta = await uow.Pagos.AddCuentaCobroAsync(new CuentaCobro
            {
                PacienteId = request.PacienteId,
                CitaId = request.CitaId,
                Subtotal = subtotalCalculado,
                PorcentajeDescuento = descuento.PorcentajeAplicado,
                MontoDescuento = descuento.MontoDescuento,
                MotivoDescuento = NormalizarOpcional(request.MotivoDescuento),
                DescuentoAutorizadoPor = descuento.MontoDescuento > 0m ? actor.UsuarioId : null,
                Observaciones = NormalizarOpcional(request.Observaciones),
                Estado = EstadoCuentaCobro.Pendiente,
                CreatedBy = actor.UsuarioId,
                UpdatedBy = actor.UsuarioId
            }, ct);

            foreach (var item in request.Detalles)
            {
                await uow.Pagos.AddDetalleAsync(new CuentaCobroDetalle
                {
                    CuentaCobroId = cuenta.Id,
                    ServicioId = item.ServicioId,
                    ProcedimientoClinicoId = item.ProcedimientoClinicoId,
                    DescripcionItem = item.DescripcionItem.Trim(),
                    Cantidad = item.Cantidad,
                    PrecioUnitario = decimal.Round(item.PrecioUnitario, 2, MidpointRounding.AwayFromZero),
                    DescuentoLinea = decimal.Round(item.DescuentoLinea, 2, MidpointRounding.AwayFromZero),
                    CreatedBy = actor.UsuarioId
                }, ct);
            }

            return await uow.Pagos.GetCuentaByIdAsync(cuenta.Id, ct) ?? cuenta;
        }, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Insert,
                EsquemaOrigen: "operacion",
                Entidad: "cuentas_cobro",
                RegistroId: cuentaFinal.Id.ToString(),
                Descripcion: $"Cuenta de cobro creada (Neto: Bs {cuentaFinal.TotalNeto:F2})."),
            actor.ToAuditContext(),
            cancellationToken);

        return cuentaFinal;
    }

    public async Task<CuentaCobro> AplicarDescuentoAsync(
        Guid cuentaCobroId,
        TipoDescuento tipoDescuento,
        decimal valorDescuento,
        string motivoDescuento,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ValidarRolCaja(actor);

        if (tipoDescuento != TipoDescuento.Ninguno && string.IsNullOrWhiteSpace(motivoDescuento))
        {
            throw new ReglaNegocioException("Debe indicar el motivo del descuento.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cuenta = await uow.Pagos.GetCuentaByIdAsync(cuentaCobroId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cuenta de cobro no encontrada.");

        if (cuenta.Estado == EstadoCuentaCobro.Anulada)
        {
            throw new ReglaNegocioException("No se puede aplicar descuento a una cuenta anulada.");
        }

        var strategy = _descuentoResolver.Resolver(tipoDescuento);
        var calculo = strategy.Calcular(cuenta.Subtotal, valorDescuento);

        if (calculo.TotalNeto < cuenta.TotalPagado)
        {
            throw new ReglaNegocioException(
                "RN-10: El descuento reduciría el total neto por debajo del monto ya pagado.");
        }

        cuenta.PorcentajeDescuento = calculo.PorcentajeAplicado;
        cuenta.MontoDescuento = calculo.MontoDescuento;
        cuenta.MotivoDescuento = NormalizarOpcional(motivoDescuento);
        cuenta.DescuentoAutorizadoPor = calculo.MontoDescuento > 0m ? actor.UsuarioId : null;
        cuenta.UpdatedBy = actor.UsuarioId;

        var actualizada = await uow.Pagos.UpdateCuentaCobroAsync(cuenta, cancellationToken);

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Update,
                EsquemaOrigen: "operacion",
                Entidad: "cuentas_cobro",
                RegistroId: actualizada.Id.ToString(),
                Descripcion: $"Descuento aplicado: Bs {calculo.MontoDescuento:F2}."),
            actor.ToAuditContext(),
            cancellationToken);

        return actualizada;
    }

    public async Task<PagoRegistradoDto> RegistrarPagoAsync(
        RegistrarPagoRequest request,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(actor);
        ValidarRolCaja(actor);

        if (request.Monto <= 0m)
        {
            throw new ReglaNegocioException("RN-10: El monto del pago debe ser mayor a cero.");
        }

        var montoRedondeado = decimal.Round(request.Monto, 2, MidpointRounding.AwayFromZero);

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cuenta = await uow.Pagos.GetCuentaByIdAsync(request.CuentaCobroId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cuenta de cobro no encontrada.");

        if (cuenta.Estado == EstadoCuentaCobro.Anulada)
        {
            throw new ReglaNegocioException("No se pueden registrar pagos sobre una cuenta anulada.");
        }

        if (cuenta.SaldoPendiente <= 0m)
        {
            throw new ReglaNegocioException("La cuenta de cobro ya se encuentra totalmente pagada.");
        }

        if (montoRedondeado > cuenta.SaldoPendiente)
        {
            throw new ReglaNegocioException(
                $"RN-10: El monto (Bs {montoRedondeado:F2}) excede el saldo pendiente actual (Bs {cuenta.SaldoPendiente:F2}).");
        }

        var ahora = _timeProvider.GetUtcNow();
        var pagoCreado = await uow.Pagos.AddPagoAsync(new Pago
        {
            CuentaCobroId = cuenta.Id,
            PacienteId = cuenta.PacienteId,
            Monto = montoRedondeado,
            Moneda = "BOB",
            MetodoPago = request.MetodoPago,
            ReferenciaOperacion = NormalizarOpcional(request.ReferenciaOperacion),
            FechaPago = ahora,
            Observaciones = NormalizarOpcional(request.Observaciones),
            CreatedBy = actor.UsuarioId,
            UpdatedBy = actor.UsuarioId
        }, cancellationToken);

        // Recargar cuenta recalculada por trigger PostgreSQL (RN-11)
        var cuentaActualizada = await uow.Pagos.GetCuentaByIdAsync(cuenta.Id, cancellationToken) ?? cuenta;

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Pago,
                EsquemaOrigen: "operacion",
                Entidad: "pagos",
                RegistroId: pagoCreado.Id.ToString(),
                Descripcion: $"Pago registrado Bs {pagoCreado.Monto:F2} ({pagoCreado.MetodoPago.ToDbValue()}). Saldo: Bs {cuentaActualizada.SaldoPendiente:F2}."),
            actor.ToAuditContext(),
            cancellationToken);

        var comprobante = new ComprobanteInternoDto(
            NumeroComprobante: pagoCreado.NumeroComprobante,
            NumeroCuenta: cuentaActualizada.NumeroCuenta,
            NombrePaciente: cuentaActualizada.Paciente?.NombreCompleto ?? string.Empty,
            MontoPagado: pagoCreado.Monto,
            Moneda: pagoCreado.Moneda,
            MetodoPago: pagoCreado.MetodoPago,
            FechaPago: pagoCreado.FechaPago,
            TotalCuentaNeto: cuentaActualizada.TotalNeto,
            TotalPagadoAcumulado: cuentaActualizada.TotalPagado,
            SaldoPendienteActual: cuentaActualizada.SaldoPendiente,
            ReferenciaOperacion: pagoCreado.ReferenciaOperacion);

        return new PagoRegistradoDto(pagoCreado, cuentaActualizada, comprobante);
    }

    public async Task<CuentaCobro> AnularPagoAsync(
        Guid cuentaCobroId,
        Guid pagoId,
        string motivoAnulacion,
        ActorContexto actor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ValidarRolCaja(actor);

        if (string.IsNullOrWhiteSpace(motivoAnulacion))
        {
            throw new ReglaNegocioException("RN-12: Debe especificar un motivo para anular el pago.");
        }

        await using var uow = await _uowFactory.CreateAsync(cancellationToken);
        var cuenta = await uow.Pagos.GetCuentaByIdAsync(cuentaCobroId, cancellationToken)
            ?? throw new RecursoNoEncontradoException("Cuenta de cobro no encontrada.");

        var pago = cuenta.Pagos.FirstOrDefault(p => p.Id == pagoId)
            ?? throw new RecursoNoEncontradoException("Pago no encontrado en la cuenta indicada.");

        if (pago.Anulado)
        {
            throw new ReglaNegocioException("El pago ya se encuentra anulado.");
        }

        pago.Anulado = true;
        pago.AnuladoEn = _timeProvider.GetUtcNow();
        pago.MotivoAnulacion = motivoAnulacion.Trim();
        pago.UpdatedBy = actor.UsuarioId;

        await uow.Pagos.UpdatePagoAsync(pago, cancellationToken);
        var cuentaActualizada = await uow.Pagos.GetCuentaByIdAsync(cuentaCobroId, cancellationToken) ?? cuenta;

        await _auditService.LogAsync(
            new AuditEntryRequest(
                Accion: AccionAuditoria.Anulacion,
                EsquemaOrigen: "operacion",
                Entidad: "pagos",
                RegistroId: pago.Id.ToString(),
                Descripcion: $"Pago anulado (Bs {pago.Monto:F2}). Motivo: {pago.MotivoAnulacion}."),
            actor.ToAuditContext(),
            cancellationToken);

        return cuentaActualizada;
    }

    private static void ValidarRolCaja(ActorContexto actor)
    {
        if (!actor.EsSecretaria && !actor.EsAdministrador)
        {
            throw new DomainException(
                "ACCESO_DENEGADO",
                "Solo los roles SECRETARIA o ADMINISTRADOR pueden gestionar cuentas de cobro y pagos.");
        }
    }

    private static async Task ValidarPropiedadPacienteAsync(
        IUnitOfWork uow,
        Guid pacienteId,
        Guid usuarioId,
        CancellationToken ct)
    {
        var paciente = await uow.Pacientes.GetByIdAsync(pacienteId, ct)
            ?? throw new RecursoNoEncontradoException("Paciente no encontrado.");

        if (paciente.UsuarioId.HasValue && paciente.UsuarioId.Value == usuarioId)
        {
            return;
        }

        var dependientes = await uow.Pacientes.GetDependientesPorTutorUsuarioIdAsync(usuarioId, ct);
        if (dependientes.Any(d => d.Id == pacienteId))
        {
            return;
        }

        throw new DomainException("ACCESO_DENEGADO", "RN-09: No tiene autorización para consultar cuentas de otro paciente.");
    }

    private static string? NormalizarOpcional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
