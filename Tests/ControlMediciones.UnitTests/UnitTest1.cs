using ControlMediciones.Application.Security;
using ControlMediciones.Application.Users;
using ControlMediciones.Application.Works;
using ControlMediciones.Domain;

namespace ControlMediciones.UnitTests;

public sealed class DomainAndValidationTests
{
    [Fact]
    public void ObraNormalizesTextAndUsesPlannedStateByDefault()
    {
        var obra = new Obra("  Reforma centro  ", "  Cliente  ");

        Assert.Equal("Reforma centro", obra.Nombre);
        Assert.Equal("Cliente", obra.Cliente);
        Assert.Equal(EstadoObra.Planificada, obra.Estado);
    }

    [Fact]
    public void ObraRequiresNonEmptyName()
    {
        Assert.Throws<ArgumentException>(() => new Obra("   "));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void ManoRejectsRoomCountsOutsideSupportedRange(int roomCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Mano(Guid.NewGuid(), "A", roomCount));
    }

    [Fact]
    public void ObraRejectsDeadlineBeforeStartWithoutChangingItsCurrentValues()
    {
        var obra = new Obra("Obra vigente");

        Assert.Throws<ArgumentException>(() => obra.Actualizar("Obra modificada", null, null,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), EstadoObra.EnCurso, null));

        Assert.Equal("Obra vigente", obra.Nombre);
    }

    [Fact]
    public void ViviendaRejectsDuplicateRoomNamesIgnoringCase()
    {
        var vivienda = new Vivienda(Guid.NewGuid(), 1, "A");

        Assert.Throws<ArgumentException>(() => vivienda.EstablecerHabitaciones(["Salón", "salón"]));
        Assert.Empty(vivienda.Habitaciones);
    }

    [Fact]
    public void UserValidatorRejectsUnsupportedRoleAndShortPassword()
    {
        var command = new CreateUserCommand("tecnico@example.com", "Técnico", "short", "Desconocido");

        var result = new CreateUserCommandValidator().Validate(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.Password));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserCommand.Role));
        Assert.Contains(RoleNames.Technician, RoleNames.All);
    }

    [Fact]
    public void ObraListValidatorAllowsOptionalStateFilter()
    {
        var result = new GetObrasQueryValidator().Validate(new GetObrasQuery(null, null, null));

        Assert.True(result.IsValid);
    }
}
