namespace ClinicaDental.Domain.Validators;

/// <summary>
/// Validador puro de notación dental FDI (ISO 3950), equivalente 1:1 a clinico.es_pieza_fdi(SMALLINT).
/// Permanentes: 11-18, 21-28, 31-38, 41-48 (32 piezas).
/// Temporales: 51-55, 61-65, 71-75, 81-85 (20 piezas).
/// </summary>
public static class PiezaFdiValidator
{
    public static bool EsPermanente(short piezaFdi) =>
        (piezaFdi >= 11 && piezaFdi <= 18)
        || (piezaFdi >= 21 && piezaFdi <= 28)
        || (piezaFdi >= 31 && piezaFdi <= 38)
        || (piezaFdi >= 41 && piezaFdi <= 48);

    public static bool EsTemporal(short piezaFdi) =>
        (piezaFdi >= 51 && piezaFdi <= 55)
        || (piezaFdi >= 61 && piezaFdi <= 65)
        || (piezaFdi >= 71 && piezaFdi <= 75)
        || (piezaFdi >= 81 && piezaFdi <= 85);

    public static bool EsValida(short piezaFdi) =>
        EsPermanente(piezaFdi) || EsTemporal(piezaFdi);

    public static bool EsValidaONula(short? piezaFdi) =>
        !piezaFdi.HasValue || EsValida(piezaFdi.Value);
}
