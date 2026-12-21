namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class ConfiguracionClinica
{
    public short Id { get; set; } = 1;
    public string NombreClinica { get; set; } = string.Empty;
    public string ZonaHoraria { get; set; } = "America/La_Paz";
    public string? DescripcionInstitucional { get; set; }
    public string? SeccionOdontopediatria { get; set; }
    public string? Direccion { get; set; }
    public string? TelefonoContacto { get; set; }
    public string? WhatsappContacto { get; set; }
    public string? EmailContacto { get; set; }
    public string? HorarioAtencionTexto { get; set; }
    public short PoliticaCancelacionHoras { get; set; } = 12;
    public short IntervaloSlotMinutos { get; set; } = 15;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
