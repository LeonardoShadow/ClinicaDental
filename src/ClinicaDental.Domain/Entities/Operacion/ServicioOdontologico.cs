using ClinicaDental.Domain.Enums;

namespace ClinicaDental.Domain.Entities.Operacion;

public sealed class ServicioOdontologico
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public AreaAtencion AreaAtencion { get; set; }
    public int DuracionMinutos { get; set; }
    public decimal PrecioReferencial { get; set; }
    public bool RequiereConsentimiento { get; set; }
    public bool VisiblePortal { get; set; } = true;
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<ProfesionalServicio> ProfesionalServicios { get; } = [];
}
