using System.Globalization;
using System.Text;

namespace ClinicaDental.Web.Services;

/// <summary>
/// Generador RFC-4180 de archivos CSV con mitigación contra CSV Formula Injection (OWASP).
/// </summary>
public static class CsvExportHelper
{
    private static readonly char[] FormulaPrefixes = ['=', '+', '-', '@', '\t', '\r'];

    public static string BuildCsv(
        IReadOnlyList<string> headers,
        IEnumerable<IReadOnlyList<object?>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        var sb = new StringBuilder();
        AppendRow(sb, headers.Select(h => (object?)h));

        foreach (IReadOnlyList<object?> row in rows)
        {
            AppendRow(sb, row);
        }

        return sb.ToString();
    }

    public static string EscapeCell(object? value)
    {
        if (value is null)
        {
            return string.Empty;
        }

        string text = value switch
        {
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };

        if (text.Length > 0 && FormulaPrefixes.Contains(text[0]))
        {
            text = "'" + text;
        }

        bool needsQuotes = text.IndexOfAny([',', '"', '\n', '\r']) >= 0;
        if (!needsQuotes)
        {
            return text;
        }

        return $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private static void AppendRow(StringBuilder sb, IEnumerable<object?> cells)
    {
        bool first = true;
        foreach (object? cell in cells)
        {
            if (!first)
            {
                sb.Append(',');
            }

            sb.Append(EscapeCell(cell));
            first = false;
        }

        sb.Append("\r\n");
    }
}
