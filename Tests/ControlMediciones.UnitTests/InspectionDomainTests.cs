using ControlMediciones.Domain;

namespace ControlMediciones.UnitTests;

public sealed class InspectionDomainTests
{
    [Fact]
    public void InspectionRemainsIncompleteUntilEveryRequiredMeasurementIsEntered()
    {
        var (inspection, first, second, _) = CreateInspection();
        var now = DateTimeOffset.UtcNow;

        first.ActualizarValor(15m, "Técnico", null, now);
        inspection.RecalcularEstado(now);

        Assert.Equal(EstadoInspeccion.Incompleta, inspection.Estado);

        second.ActualizarValor(11m, "Técnico", null, now);
        inspection.RecalcularEstado(now.AddMinutes(1));

        Assert.Equal(EstadoInspeccion.Favorable, inspection.Estado);
    }

    [Fact]
    public void InspectionIsUnfavorableWhenAnyRequiredMeasurementIsBelowItsSnapshotMinimum()
    {
        var (inspection, first, second, _) = CreateInspection();
        var now = DateTimeOffset.UtcNow;

        first.ActualizarValor(9m, "Técnico", null, now);
        second.ActualizarValor(12m, "Técnico", null, now);
        inspection.RecalcularEstado(now.AddMinutes(1));

        Assert.Equal(EstadoInspeccion.Desfavorable, inspection.Estado);
        Assert.Equal(ResultadoMedicion.Desfavorable, first.Resultado);
    }

    [Fact]
    public void UpdatingANormativeRuleDoesNotChangeTheInspectionSnapshot()
    {
        var (inspection, first, second, rule) = CreateInspection();
        var now = DateTimeOffset.UtcNow;

        rule.Actualizar(20m, "l/s", obligatoria: true);
        first.ActualizarValor(15m, "Técnico", null, now);
        second.ActualizarValor(15m, "Técnico", null, now);
        inspection.RecalcularEstado(now.AddMinutes(1));

        Assert.Equal("RITE-2026.1", first.VersionNormativaAplicada);
        Assert.Equal(10m, first.MinimoAplicado);
        Assert.Equal(EstadoInspeccion.Favorable, inspection.Estado);
    }

    private static (Inspeccion Inspection, Medicion First, Medicion Second, ReglaNormativa Rule) CreateInspection()
    {
        var version = new VersionNormativa("RITE-2026.1", "Normativa 2026", new DateOnly(2026, 1, 1));
        var firstPoint = new PuntoMedicion("ADM-01", "Admisión dormitorio", TipoPuntoMedicion.Admision, "l/s");
        var secondPoint = new PuntoMedicion("EXT-01", "Extracción baño", TipoPuntoMedicion.Extraccion, "l/s");
        var rule = new ReglaNormativa(version.Id, firstPoint.Id, 10m, "l/s", obligatoria: true);
        var secondRule = new ReglaNormativa(version.Id, secondPoint.Id, 10m, "l/s", obligatoria: true);
        var inspection = new Inspeccion(Guid.NewGuid(), Guid.NewGuid(), "tecnico-1", new DateOnly(2026, 5, 1),
            version.Id, version.Codigo, DateTimeOffset.UtcNow);
        var first = new Medicion(inspection.Id, Guid.NewGuid(), firstPoint.Id, firstPoint.Codigo,
            firstPoint.Nombre, firstPoint.Tipo, version.Codigo, rule.Minimo, rule.Unidad, rule.Obligatoria);
        var second = new Medicion(inspection.Id, Guid.NewGuid(), secondPoint.Id, secondPoint.Codigo,
            secondPoint.Nombre, secondPoint.Tipo, version.Codigo, secondRule.Minimo, secondRule.Unidad,
            secondRule.Obligatoria);
        inspection.AgregarMedicion(first);
        inspection.AgregarMedicion(second);

        return (inspection, first, second, rule);
    }
}