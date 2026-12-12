using ControlMediciones.Application.Inspections;
using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Works;

public sealed record CrearObraConEstructuraCommand(CrearObraConEstructuraInput Estructura) : IRequest<ObraDto>;

public sealed class CrearObraConEstructuraCommandValidator : AbstractValidator<CrearObraConEstructuraCommand>
{
    public CrearObraConEstructuraCommandValidator() =>
        RuleFor(command => command.Estructura).SetValidator(new CrearObraConEstructuraInputValidator());
}

public sealed class CrearObraConEstructuraCommandHandler(
    IObraEstructuraRepository obrasEstructuradas,
    IObrasRepository obras,
    INormativaRepository normativa)
    : IRequestHandler<CrearObraConEstructuraCommand, ObraDto>
{
    public async Task<ObraDto> Handle(CrearObraConEstructuraCommand request, CancellationToken cancellationToken)
    {
        var estructura = request.Estructura;
        var tipos = await PrevisualizarObraConEstructuraQueryHandler.ObtenerTiposActivosAsync(
            estructura, normativa, cancellationToken);
        var obra = CrearGrafo(estructura, tipos);
        await obrasEstructuradas.CrearAsync(obra, cancellationToken);
        return (await obras.GetByIdAsync(obra.Id, cancellationToken))!;
    }

    private static Obra CrearGrafo(CrearObraConEstructuraInput estructura,
        IReadOnlyDictionary<Guid, TipoHabitacionDto> tipos)
    {
        var obra = new Obra(estructura.Nombre, estructura.Cliente, estructura.Direccion, estructura.FechaInicio,
            estructura.FechaLimiteEntrega, estructura.Observaciones);
        foreach (var portalInput in estructura.Portales)
        {
            var portal = new Portal(obra.Id, portalInput.Nombre, portalInput.Observaciones);
            obra.Portales.Add(portal);
            foreach (var escaleraInput in portalInput.Escaleras)
            {
                var escalera = new Escalera(portal.Id, escaleraInput.Nombre);
                portal.Escaleras.Add(escalera);
                foreach (var plantaInput in escaleraInput.Plantas)
                {
                    var planta = new Planta(escalera.Id, plantaInput.Numero);
                    escalera.Plantas.Add(planta);
                    foreach (var manoInput in plantaInput.Manos)
                    {
                        var cantidadHabitaciones = manoInput.Habitaciones.Sum(habitacion => habitacion.Cantidad);
                        var mano = new Mano(planta.Id, manoInput.Nombre, cantidadHabitaciones);
                        planta.Manos.Add(mano);
                        var habitaciones = new List<ConfiguracionHabitacion>();
                        foreach (var composicion in manoInput.Habitaciones)
                        {
                            var tipo = tipos[composicion.TipoHabitacionId];
                            mano.ComposicionHabitaciones.Add(new ComposicionHabitacionMano(
                                mano.Id, tipo.Id, composicion.Cantidad));
                            for (var index = 1; index <= composicion.Cantidad; index++)
                            {
                                habitaciones.Add(new ConfiguracionHabitacion($"{tipo.Codigo} {index}", tipo.Id));
                            }
                        }

                        var vivienda = new Vivienda(mano.Id, "1");
                        vivienda.EstablecerHabitaciones(habitaciones);
                        mano.Viviendas.Add(vivienda);
                    }
                }
            }
        }

        return obra;
    }
}