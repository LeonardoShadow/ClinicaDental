using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicaDental.Infrastructure.Persistence.ValueConverters;

/// <summary>
/// Garantiza que todo DateTimeOffset (ej. UTC-4 de America/La_Paz) se normalice a UTC (offset 0)
/// antes de escribirse en columnas PostgreSQL timestamptz, cumpliendo el contrato estricto de Npgsql.
/// </summary>
internal sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    public UtcDateTimeOffsetConverter()
        : base(v => v.ToUniversalTime(), v => v.ToUniversalTime())
    {
    }
}
