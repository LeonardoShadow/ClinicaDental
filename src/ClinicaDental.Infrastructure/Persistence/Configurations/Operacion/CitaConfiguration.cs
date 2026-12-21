using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Infrastructure.Persistence.ValueConverters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClinicaDental.Infrastructure.Persistence.Configurations.Operacion;

internal sealed class CitaConfiguration : IEntityTypeConfiguration<Cita>
{
    public void Configure(EntityTypeBuilder<Cita> builder)
    {
        builder.ToTable("citas", "operacion", tb =>
        {
            tb.HasTrigger("trg_citas_historial_estado");
            tb.HasTrigger("trg_citas_no_delete");
            tb.HasTrigger("trg_citas_transicion_estado");
            tb.HasTrigger("trg_citas_updated_at");
            tb.HasTrigger("trg_citas_validar_agenda");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CodigoReserva)
            .HasColumnName("codigo_reserva")
            .HasMaxLength(24)
            .HasDefaultValueSql("('CIT-'::text || upper(substr(replace((gen_random_uuid())::text, '-'::text, ''::text), 1, 10)))")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.PacienteId)
            .HasColumnName("paciente_id")
            .IsRequired();

        builder.Property(x => x.TutorId)
            .HasColumnName("tutor_id");

        builder.Property(x => x.ProfesionalId)
            .HasColumnName("profesional_id")
            .IsRequired();

        builder.Property(x => x.ServicioId)
            .HasColumnName("servicio_id")
            .IsRequired();

        builder.Property(x => x.FechaHoraInicio)
            .HasColumnName("fecha_hora_inicio")
            .IsRequired();

        builder.Property(x => x.FechaHoraFin)
            .HasColumnName("fecha_hora_fin")
            .IsRequired();

        builder.Property(x => x.DuracionMinutos)
            .HasColumnName("duracion_minutos")
            .IsRequired();

        builder.Property(x => x.PrecioAcordado)
            .HasColumnName("precio_acordado")
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(x => x.CanalReserva)
            .HasColumnName("canal_reserva")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.CanalReserva)
            .IsRequired();

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasMaxLength(20)
            .HasConversion(DomainEnumConverters.EstadoCita)
            .IsRequired();

        builder.Property(x => x.EsAtencionInfantil)
            .HasColumnName("es_atencion_infantil")
            .IsRequired();

        builder.Property(x => x.MotivoConsultaInicial)
            .HasColumnName("motivo_consulta_inicial")
            .HasMaxLength(300);

        builder.Property(x => x.ObservacionesRecepcion)
            .HasColumnName("observaciones_recepcion")
            .HasMaxLength(300);

        builder.Property(x => x.MotivoCancelacion)
            .HasColumnName("motivo_cancelacion")
            .HasMaxLength(300);

        builder.Property(x => x.ConfirmadaPor)
            .HasColumnName("confirmada_por");

        builder.Property(x => x.ConfirmadaEn)
            .HasColumnName("confirmada_en");

        builder.Property(x => x.LlegadaEn)
            .HasColumnName("llegada_en");

        builder.Property(x => x.CanceladaEn)
            .HasColumnName("cancelada_en");

        builder.Property(x => x.CitaReprogramadaDeId)
            .HasColumnName("cita_reprogramada_de_id");

        builder.Property(x => x.VersionConcurrencia)
            .HasColumnName("version_concurrencia")
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasDefaultValueSql("now()")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by");

        builder.Property(x => x.UpdatedBy)
            .HasColumnName("updated_by");

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.HasOne(x => x.Paciente)
            .WithMany(p => p.Citas)
            .HasForeignKey(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Tutor)
            .WithMany()
            .HasForeignKey(x => x.TutorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Profesional)
            .WithMany()
            .HasForeignKey(x => x.ProfesionalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Servicio)
            .WithMany()
            .HasForeignKey(x => x.ServicioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CitaReprogramadaDe)
            .WithMany()
            .HasForeignKey(x => x.CitaReprogramadaDeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
