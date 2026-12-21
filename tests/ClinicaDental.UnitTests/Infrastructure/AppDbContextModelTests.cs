using ClinicaDental.Domain.Entities.Operacion;
using ClinicaDental.Domain.ReadModels;
using ClinicaDental.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ClinicaDental.UnitTests.Infrastructure;

public sealed class AppDbContextModelTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=clinica_dental;Username=postgres")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void Model_ConfiguresAll32TablesAnd10ViewsAnd2FunctionRows()
    {
        using AppDbContext context = CreateContext();
        IModel model = context.Model;

        var entityTypes = model.GetEntityTypes().ToList();
        Assert.Equal(44, entityTypes.Count);

        IEntityType? citaType = model.FindEntityType(typeof(Cita));
        Assert.NotNull(citaType);
        Assert.Equal("citas", citaType.GetTableName());
        Assert.Equal("operacion", citaType.GetSchema());
        Assert.True(citaType.FindProperty(nameof(Cita.VersionConcurrencia))?.IsConcurrencyToken);

        IEntityType? cuentaType = model.FindEntityType(typeof(CuentaCobro));
        Assert.NotNull(cuentaType);
        Assert.Equal("(subtotal - monto_descuento)", cuentaType.FindProperty(nameof(CuentaCobro.TotalNeto))?.GetComputedColumnSql());
        Assert.True(cuentaType.FindProperty(nameof(CuentaCobro.TotalNeto))?.GetIsStored());
        Assert.Equal("((subtotal - monto_descuento) - total_pagado)", cuentaType.FindProperty(nameof(CuentaCobro.SaldoPendiente))?.GetComputedColumnSql());
        Assert.True(cuentaType.FindProperty(nameof(CuentaCobro.SaldoPendiente))?.GetIsStored());

        IEntityType? detalleType = model.FindEntityType(typeof(CuentaCobroDetalle));
        Assert.NotNull(detalleType);
        Assert.True(detalleType.FindProperty(nameof(CuentaCobroDetalle.SubtotalLinea))?.GetIsStored());

        IEntityType? reporte09Type = model.FindEntityType(typeof(Reporte09HistorialAtencionRow));
        Assert.NotNull(reporte09Type);
        Assert.Null(reporte09Type.FindPrimaryKey());
        Assert.Equal("vw_reporte_09_historial_atenciones_paciente", reporte09Type.GetViewName());
        Assert.Equal("clinico", reporte09Type.GetViewSchema());
    }
}
