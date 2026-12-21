using ClinicaDental.Domain.Exceptions;
using ClinicaDental.Infrastructure.Persistence.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClinicaDental.UnitTests.Infrastructure;

public sealed class PostgresExceptionTranslatorTests
{
    [Theory]
    [InlineData("excl_citas_profesional_solapamiento", "profesional")]
    [InlineData("excl_citas_paciente_solapamiento", "paciente")]
    [InlineData("ex_horarios_laborales_sin_solape", "horario laboral")]
    public void ExclusionViolation_23P01_TranslatesToHorarioOcupadoException(
        string constraintName,
        string expectedKeyword)
    {
        var pgEx = new PostgresException(
            messageText: "conflicting key value violates exclusion constraint",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.ExclusionViolation,
            constraintName: constraintName);

        var wrapped = new DbUpdateException("Error saving changes", pgEx);

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(wrapped);

        var horarioEx = Assert.IsType<HorarioOcupadoException>(translated);
        Assert.Contains(expectedKeyword, horarioEx.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Same(pgEx, horarioEx.InnerException);
    }

    [Fact]
    public void CheckViolation_23514_WithRnMessage_ExtractsRuleCode()
    {
        var pgEx = new PostgresException(
            messageText: "RN-08: El rol ADMINISTRADOR no puede recibir permisos del módulo CLINICO.",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.CheckViolation);

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(pgEx);

        var rnEx = Assert.IsType<ReglaNegocioException>(translated);
        Assert.Equal("RN-08", rnEx.CodigoError);
        Assert.Contains("ADMINISTRADOR", rnEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CheckViolation_23514_TransicionInvalida_TranslatesToTransicionCitaInvalidaException()
    {
        var pgEx = new PostgresException(
            messageText: "Transición de estado no permitida: PENDIENTE -> FINALIZADA.",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.CheckViolation);

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(pgEx);

        var transEx = Assert.IsType<TransicionCitaInvalidaException>(translated);
        Assert.Contains("PENDIENTE", transEx.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RestrictViolation_23001_Rn12_TranslatesToReglaNegocioRn12()
    {
        var pgEx = new PostgresException(
            messageText: "RN-12: No se permite eliminación física en citas.",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.RestrictViolation);

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(pgEx);

        var rnEx = Assert.IsType<ReglaNegocioException>(translated);
        Assert.Equal("RN-12", rnEx.CodigoError);
    }

    [Fact]
    public void UniqueViolation_23505_Email_TranslatesToConflictoUnico()
    {
        var pgEx = new PostgresException(
            messageText: "duplicate key value violates unique constraint",
            severity: "ERROR",
            invariantSeverity: "ERROR",
            sqlState: PostgresErrorCodes.UniqueViolation,
            constraintName: "uq_cuentas_usuario_email");

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(pgEx);

        var rnEx = Assert.IsType<ReglaNegocioException>(translated);
        Assert.Equal("CONFLICTO_UNICO", rnEx.CodigoError);
        Assert.Contains("correo", rnEx.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DbUpdateConcurrencyException_TranslatesToConflictoConcurrenciaException()
    {
        var concurrencyEx = new DbUpdateConcurrencyException("Concurrency conflict");

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(concurrencyEx);

        Assert.IsType<ConflictoConcurrenciaException>(translated);
    }

    [Fact]
    public void NonDatabaseException_ReturnsNull()
    {
        var ioEx = new InvalidOperationException("Unrelated error");

        DomainException? translated = PostgresExceptionTranslator.TryTranslate(ioEx);

        Assert.Null(translated);
    }
}
