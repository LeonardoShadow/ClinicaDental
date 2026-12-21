using System.Text.RegularExpressions;
using ClinicaDental.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClinicaDental.Infrastructure.Persistence.Exceptions;

public static partial class PostgresExceptionTranslator
{
    [GeneratedRegex(@"RN-\d{2}(?:/RN-\d{2})*", RegexOptions.CultureInvariant)]
    private static partial Regex ReglaNegocioRegex();

    public static DomainException? TryTranslate(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is DomainException domainException)
        {
            return domainException;
        }

        if (exception is DbUpdateConcurrencyException concurrencyException)
        {
            return new ConflictoConcurrenciaException(
                "El registro fue modificado por otro usuario. Recargue los datos e intente nuevamente.",
                concurrencyException);
        }

        PostgresException? pgException = FindPostgresException(exception);
        if (pgException is null)
        {
            return null;
        }

        return TranslatePostgresException(pgException);
    }

    public static Exception TranslateOrReturn(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return TryTranslate(exception) ?? exception;
    }

    public static DomainException TranslatePostgresException(PostgresException pgException)
    {
        ArgumentNullException.ThrowIfNull(pgException);

        return pgException.SqlState switch
        {
            PostgresErrorCodes.ExclusionViolation => TranslateExclusionViolation(pgException),
            PostgresErrorCodes.CheckViolation => TranslateCheckViolation(pgException),
            PostgresErrorCodes.RestrictViolation => TranslateRestrictViolation(pgException),
            PostgresErrorCodes.UniqueViolation => TranslateUniqueViolation(pgException),
            PostgresErrorCodes.ForeignKeyViolation => new ReglaNegocioException(
                "REFERENCIA_INVALIDA",
                "No se pudo completar la operación porque existe una referencia inexistente o dependiente.",
                pgException),
            _ => new DomainException(
                $"PG_{pgException.SqlState}",
                string.IsNullOrWhiteSpace(pgException.MessageText)
                    ? "Ocurrió un error en la base de datos al procesar la operación."
                    : pgException.MessageText,
                pgException)
        };
    }

    private static HorarioOcupadoException TranslateExclusionViolation(PostgresException pgException)
    {
        string message = pgException.ConstraintName switch
        {
            "excl_citas_profesional_solapamiento" =>
                "RN-01/RN-15: El profesional ya tiene una cita reservada en el horario seleccionado.",
            "excl_citas_paciente_solapamiento" =>
                "RN-01: El paciente ya tiene otra cita programada que se solapa con el horario seleccionado.",
            "ex_horarios_laborales_sin_solape" =>
                "El horario laboral se solapa con otro turno vigente del mismo profesional.",
            _ =>
                "RN-01/RN-15: El horario seleccionado ya fue ocupado por otra reserva."
        };

        return new HorarioOcupadoException(message, pgException);
    }

    private static DomainException TranslateCheckViolation(PostgresException pgException)
    {
        string messageText = pgException.MessageText ?? string.Empty;

        if (messageText.Contains("Transición", StringComparison.OrdinalIgnoreCase))
        {
            return new TransicionCitaInvalidaException(messageText, pgException);
        }

        Match match = ReglaNegocioRegex().Match(messageText);
        if (match.Success)
        {
            return new ReglaNegocioException(match.Value, messageText, pgException);
        }

        (string code, string friendlyMessage) = pgException.ConstraintName switch
        {
            "ck_roles_admin_sin_clinico" =>
                ("RN-08", "RN-08: El rol ADMINISTRADOR no puede tener acceso clínico."),
            "ck_auditoria_sin_fuga_clinica" =>
                ("RN-13", "RN-13: La auditoría del esquema clínico no puede registrar valores anteriores ni nuevos."),
            "ck_cuentas_no_sobrepago" =>
                ("RN-10", "RN-10: El total pagado no puede superar el total neto de la cuenta de cobro."),
            "ck_cuentas_anulacion_sin_pagos" =>
                ("RN-11", "RN-11: No se puede anular una cuenta de cobro que mantiene pagos activos."),
            "ck_cuentas_descuento_valido" =>
                ("RN-10", "RN-10: El monto de descuento no puede superar el subtotal de la cuenta."),
            "ck_cuentas_motivo_descuento" =>
                ("RN-10", "RN-10: Todo descuento aplicado debe especificar un motivo."),
            "diagnosticos_pieza_dental_fdi_check" or "procedimientos_clinicos_pieza_dental_fdi_check" =>
                ("FDI_INVALIDA", "La pieza dental indicada no corresponde a una pieza FDI válida."),
            "ck_citas_duracion_coherente" or "ck_citas_rango" =>
                ("RN-03", "RN-03: El rango horario de la cita no coincide con la duración del servicio."),
            _ =>
                ("REGLA_NEGOCIO", string.IsNullOrWhiteSpace(messageText)
                    ? "Se infringió una regla de integridad definida en la base de datos."
                    : messageText)
        };

        return new ReglaNegocioException(code, friendlyMessage, pgException);
    }

    private static ReglaNegocioException TranslateRestrictViolation(PostgresException pgException)
    {
        string messageText = pgException.MessageText ?? string.Empty;
        string code = messageText.Contains("RN-12", StringComparison.OrdinalIgnoreCase)
            || messageText.Contains("eliminación física", StringComparison.OrdinalIgnoreCase)
            || messageText.Contains("inmutable", StringComparison.OrdinalIgnoreCase)
            ? "RN-12"
            : "RESTRICT_VIOLATION";

        string message = string.IsNullOrWhiteSpace(messageText)
            ? "RN-12: Operación restringida por integridad histórica o inmutabilidad."
            : messageText;

        return new ReglaNegocioException(code, message, pgException);
    }

    private static ReglaNegocioException TranslateUniqueViolation(PostgresException pgException)
    {
        string message = pgException.ConstraintName switch
        {
            "uq_cuentas_usuario_email" => "Ya existe una cuenta de usuario registrada con ese correo electrónico.",
            "uq_pacientes_doc" => "Ya existe un paciente registrado con ese documento de identidad.",
            "uq_pacientes_codigo" => "Ya existe un paciente con ese código.",
            "uq_tutores_doc" => "Ya existe un tutor registrado con ese documento de identidad.",
            "uq_empleados_doc" => "Ya existe un empleado registrado con ese documento de identidad.",
            "uq_profesionales_matricula" => "Ya existe un profesional registrado con esa matrícula profesional.",
            "uq_citas_codigo_reserva" => "Ya existe una cita registrada con ese código de reserva.",
            "uq_cuentas_cobro_numero" => "Ya existe una cuenta de cobro con ese número.",
            "uq_pagos_comprobante" => "Ya existe un pago con ese número de comprobante.",
            "uq_expedientes_paciente" => "El paciente ya cuenta con un expediente clínico activo.",
            "uq_atenciones_cita" => "La cita ya tiene una atención clínica registrada.",
            "uq_servicios_codigo" => "Ya existe un servicio odontológico con ese código.",
            _ => "Ya existe un registro duplicado para un campo que debe ser único."
        };

        return new ReglaNegocioException("CONFLICTO_UNICO", message, pgException);
    }

    private static PostgresException? FindPostgresException(Exception exception)
    {
        Exception? current = exception;
        while (current is not null)
        {
            if (current is PostgresException pgException)
            {
                return pgException;
            }

            current = current.InnerException;
        }

        return null;
    }
}
