using System.Text.Json;
using ClinicaDental.Application.Abstractions.Persistence;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Domain.Entities.Seguridad;

namespace ClinicaDental.Application.Services.Security;

public sealed class AuditService(
    IUnitOfWorkFactory unitOfWorkFactory,
    TimeProvider? timeProvider = null) : IAuditService
{
    private static readonly HashSet<string> ValidSchemas =
    [
        "seguridad",
        "operacion",
        "clinico",
        "satelite"
    ];

    private readonly IUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public async Task<BitacoraAuditoria> LogAsync(
        AuditEntryRequest request,
        AuditContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.EsquemaOrigen);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Entidad);

        string esquema = request.EsquemaOrigen.Trim().ToLowerInvariant();
        if (!ValidSchemas.Contains(esquema))
        {
            throw new ArgumentException(
                $"Esquema de auditoría no permitido: '{request.EsquemaOrigen}'.",
                nameof(request));
        }

        // RN-13 / ck_auditoria_sin_fuga_clinica:
        // Jamás persistir payloads clínicos en valores_anteriores ni valores_nuevos.
        bool esClinico = string.Equals(esquema, "clinico", StringComparison.Ordinal);

        var registro = new BitacoraAuditoria
        {
            UsuarioId = context.UsuarioId,
            RolActivo = Truncate(context.RolActivo?.Trim().ToUpperInvariant(), 30),
            Accion = request.Accion,
            EsquemaOrigen = esquema,
            Entidad = Truncate(request.Entidad.Trim().ToLowerInvariant(), 100)!,
            RegistroId = Truncate(request.RegistroId?.Trim(), 64),
            ColumnasModificadas = NormalizeColumnsToJson(request.ColumnasModificadas),
            ValoresAnteriores = esClinico ? null : request.ValoresAnteriores,
            ValoresNuevos = esClinico ? null : request.ValoresNuevos,
            CorrelacionId = context.CorrelacionId ?? Guid.NewGuid(),
            IpOrigen = Truncate(context.IpOrigen?.Trim(), 45),
            UserAgent = Truncate(context.UserAgent?.Trim(), 300),
            Descripcion = Truncate(request.Descripcion?.Trim(), 500),
            OcurridoEn = _timeProvider.GetUtcNow()
        };

        await using IUnitOfWork uow = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        return await uow.Seguridad.AddAuditoriaAsync(registro, cancellationToken);
    }

    private static string? NormalizeColumnsToJson(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string trimmed = raw.Trim();
        if (trimmed.StartsWith('[') || trimmed.StartsWith('{'))
        {
            return trimmed;
        }

        string[] columns = trimmed
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return columns.Length == 0 ? null : JsonSerializer.Serialize(columns);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
