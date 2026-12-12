using ControlMediciones.Application.Inspections;
using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Works;

public sealed record CrearObraConEstructuraInput(
    string Nombre,
    string? Cliente,
    string? Direccion,
    DateOnly? FechaInicio,
    DateOnly? FechaLimiteEntrega,
    string? Observaciones,
    IReadOnlyList<PortalEstructuraInput> Portales);

public sealed record PortalEstructuraInput(
    string Nombre,
    string? Observaciones,
    IReadOnlyList<EscaleraEstructuraInput> Escaleras);

public sealed record EscaleraEstructuraInput(string Nombre, IReadOnlyList<PlantaEstructuraInput> Plantas);

public sealed record PlantaEstructuraInput(int Numero, IReadOnlyList<ManoEstructuraInput> Manos);

public sealed record ManoEstructuraInput(string Nombre, IReadOnlyList<ComposicionHabitacionInput> Habitaciones);

public sealed record ComposicionHabitacionInput(Guid TipoHabitacionId, int Cantidad);

public sealed record PrevisualizacionObraDto(
    DateOnly FechaNormativa,
    string? VersionNormativaCodigo,
    int PortalCount,
    int EscaleraCount,
    int PlantaCount,
    int ManoCount,
    int ViviendaCount,
    int HabitacionCount,
    long? PuntosMedicionEstimados,
    bool EstimacionDisponible);

public interface IObraEstructuraRepository
{
    Task CrearAsync(Obra obra, CancellationToken cancellationToken);
}

public sealed class CrearObraConEstructuraInputValidator : AbstractValidator<CrearObraConEstructuraInput>
{
    public CrearObraConEstructuraInputValidator()
    {
        RuleFor(input => input.Nombre).NotEmpty().MaximumLength(160);
        RuleFor(input => input.Cliente).MaximumLength(160);
        RuleFor(input => input.Direccion).MaximumLength(300);
        RuleFor(input => input.Observaciones).MaximumLength(2000);
        RuleFor(input => input.FechaLimiteEntrega).Must((input, fecha) =>
                fecha is null || input.FechaInicio is null || fecha >= input.FechaInicio)
            .WithMessage("La fecha límite no puede ser anterior a la fecha de inicio.");
        RuleFor(input => input.Portales).NotEmpty().Must(portales => portales.Count <= 50)
            .WithMessage("La obra no puede tener más de 50 portales.");
        RuleFor(input => input.Portales).Must(NombresUnicos)
            .WithMessage("Los nombres de los portales deben ser únicos dentro de la obra.");
        RuleFor(input => input).Must(input => ContarViviendas(input) <= 5000)
            .WithMessage("La estructura no puede generar más de 5000 viviendas.");
        RuleFor(input => input).Must(input => ContarHabitaciones(input) <= 100_000)
            .WithMessage("La estructura no puede generar más de 100000 habitaciones.");
        RuleForEach(input => input.Portales).SetValidator(new PortalEstructuraInputValidator());
    }

    private static bool NombresUnicos(IReadOnlyList<PortalEstructuraInput> portales) =>
        portales.Select(portal => portal.Nombre.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()
        == portales.Count;

    private static long ContarViviendas(CrearObraConEstructuraInput input) =>
        input.Portales.SelectMany(portal => portal.Escaleras)
            .SelectMany(escalera => escalera.Plantas)
            .Sum(planta => (long)planta.Manos.Count);

    private static long ContarHabitaciones(CrearObraConEstructuraInput input) =>
        input.Portales.SelectMany(portal => portal.Escaleras)
            .SelectMany(escalera => escalera.Plantas)
            .SelectMany(planta => planta.Manos)
            .Sum(mano => mano.Habitaciones.Sum(habitacion => (long)habitacion.Cantidad));
}

public sealed class PortalEstructuraInputValidator : AbstractValidator<PortalEstructuraInput>
{
    public PortalEstructuraInputValidator()
    {
        RuleFor(portal => portal.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(portal => portal.Observaciones).MaximumLength(1000);
        RuleFor(portal => portal.Escaleras).NotEmpty().Must(escaleras => escaleras.Count <= 20);
        RuleFor(portal => portal.Escaleras).Must(escaleras =>
                escaleras.Select(escalera => escalera.Nombre.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                == escaleras.Count)
            .WithMessage("Los nombres de las escaleras deben ser únicos dentro del portal.");
        RuleForEach(portal => portal.Escaleras).SetValidator(new EscaleraEstructuraInputValidator());
    }
}

public sealed class EscaleraEstructuraInputValidator : AbstractValidator<EscaleraEstructuraInput>
{
    public EscaleraEstructuraInputValidator()
    {
        RuleFor(escalera => escalera.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(escalera => escalera.Plantas).NotEmpty().Must(plantas => plantas.Count <= 100);
        RuleFor(escalera => escalera.Plantas).Must(plantas => plantas.Select(planta => planta.Numero).Distinct().Count()
                == plantas.Count)
            .WithMessage("No se puede repetir el número de planta dentro de una escalera.");
        RuleForEach(escalera => escalera.Plantas).SetValidator(new PlantaEstructuraInputValidator());
    }
}

public sealed class PlantaEstructuraInputValidator : AbstractValidator<PlantaEstructuraInput>
{
    public PlantaEstructuraInputValidator()
    {
        RuleFor(planta => planta.Numero).InclusiveBetween(-10, 200);
        RuleFor(planta => planta.Manos).NotEmpty().Must(manos => manos.Count <= 20);
        RuleFor(planta => planta.Manos).Must(manos =>
                manos.Select(mano => mano.Nombre.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                == manos.Count)
            .WithMessage("Los nombres de las manos deben ser únicos dentro de una planta.");
        RuleForEach(planta => planta.Manos).SetValidator(new ManoEstructuraInputValidator());
    }
}

public sealed class ManoEstructuraInputValidator : AbstractValidator<ManoEstructuraInput>
{
    public ManoEstructuraInputValidator()
    {
        RuleFor(mano => mano.Nombre).NotEmpty().MaximumLength(80);
        RuleFor(mano => mano.Habitaciones).NotEmpty().Must(habitaciones => habitaciones.Count <= 20);
        RuleFor(mano => mano.Habitaciones).Must(habitaciones =>
                habitaciones.All(habitacion => habitacion.TipoHabitacionId != Guid.Empty)
                && habitaciones.Select(habitacion => habitacion.TipoHabitacionId).Distinct().Count()
                == habitaciones.Count)
            .WithMessage("Cada tipo de habitación debe aparecer una sola vez y tener un identificador válido.");
        RuleFor(mano => mano.Habitaciones).Must(habitaciones => habitaciones.Sum(habitacion => habitacion.Cantidad) <= 20)
            .WithMessage("Una mano no puede contener más de 20 habitaciones.");
        RuleForEach(mano => mano.Habitaciones).SetValidator(new ComposicionHabitacionInputValidator());
    }
}

public sealed class ComposicionHabitacionInputValidator : AbstractValidator<ComposicionHabitacionInput>
{
    public ComposicionHabitacionInputValidator()
    {
        RuleFor(habitacion => habitacion.TipoHabitacionId).NotEmpty();
        RuleFor(habitacion => habitacion.Cantidad).InclusiveBetween(1, 20);
    }
}

public sealed record PrevisualizarObraConEstructuraQuery(CrearObraConEstructuraInput Estructura)
    : IRequest<PrevisualizacionObraDto>;

public sealed class PrevisualizarObraConEstructuraQueryValidator
    : AbstractValidator<PrevisualizarObraConEstructuraQuery>
{
    public PrevisualizarObraConEstructuraQueryValidator() =>
        RuleFor(query => query.Estructura).SetValidator(new CrearObraConEstructuraInputValidator());
}

public sealed class PrevisualizarObraConEstructuraQueryHandler(INormativaRepository normativa)
    : IRequestHandler<PrevisualizarObraConEstructuraQuery, PrevisualizacionObraDto>
{
    public async Task<PrevisualizacionObraDto> Handle(PrevisualizarObraConEstructuraQuery request,
        CancellationToken cancellationToken)
    {
        var estructura = request.Estructura;
        var fecha = estructura.FechaInicio ?? DateOnly.FromDateTime(DateTime.UtcNow);
        await ObtenerTiposActivosAsync(estructura, normativa, cancellationToken);
        var version = await normativa.GetVersionNormativaAplicableAsync(fecha, cancellationToken);
        var portales = estructura.Portales;
        var escaleras = portales.SelectMany(portal => portal.Escaleras).ToArray();
        var plantas = escaleras.SelectMany(escalera => escalera.Plantas).ToArray();
        var manos = plantas.SelectMany(planta => planta.Manos).ToArray();
        var viviendas = manos.Length;
        var habitaciones = manos.Sum(mano => mano.Habitaciones.Sum(configuracion => configuracion.Cantidad));
        long? puntos = version is null ? null : CalcularPuntosEstimados(manos, version);

        return new PrevisualizacionObraDto(fecha, version?.Codigo, portales.Count, escaleras.Length, plantas.Length,
            manos.Length, viviendas, habitaciones, puntos, version is not null);
    }

    internal static async Task<IReadOnlyDictionary<Guid, TipoHabitacionDto>> ObtenerTiposActivosAsync(
        CrearObraConEstructuraInput estructura, INormativaRepository normativa, CancellationToken cancellationToken)
    {
        var ids = estructura.Portales.SelectMany(portal => portal.Escaleras)
            .SelectMany(escalera => escalera.Plantas)
            .SelectMany(planta => planta.Manos)
            .SelectMany(mano => mano.Habitaciones)
            .Select(habitacion => habitacion.TipoHabitacionId)
            .Distinct()
            .ToHashSet();
        var tipos = await normativa.GetTiposHabitacionAsync(cancellationToken);
        var disponibles = tipos.Where(tipo => tipo.Activo && ids.Contains(tipo.Id)).ToDictionary(tipo => tipo.Id);
        if (disponibles.Count != ids.Count)
        {
            throw new ValidationException("La estructura contiene tipos de habitación inexistentes o inactivos.");
        }

        return disponibles;
    }

    internal static long CalcularPuntosEstimados(IReadOnlyList<ManoEstructuraInput> manos, VersionNormativa version)
    {
        var reglasGenerales = version.Reglas.Count(regla => regla.PuntoMedicion?.TipoHabitacionId is null);
        var reglasPorTipo = version.Reglas
            .Where(regla => regla.PuntoMedicion?.TipoHabitacionId.HasValue == true)
            .GroupBy(regla => regla.PuntoMedicion!.TipoHabitacionId!.Value)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Count());
        var total = (long)manos.Count * reglasGenerales;
        foreach (var mano in manos)
        {
            total += mano.Habitaciones.Sum(habitacion => (long)habitacion.Cantidad
                * reglasPorTipo.GetValueOrDefault(habitacion.TipoHabitacionId));
        }

        return total;
    }
}