using ControlMediciones.Domain;
using FluentValidation;
using MediatR;

namespace ControlMediciones.Application.Notifications;

public sealed record NotificationDto(
    Guid Id,
    TipoNotificacion Tipo,
    string Titulo,
    string Mensaje,
    string Ruta,
    DateTimeOffset CreadaEnUtc,
    DateTimeOffset? LeidaEnUtc);

public interface INotificationRepository
{
    Task<IReadOnlyList<NotificationDto>> GetForUserAsync(string userId, bool soloNoLeidas,
        CancellationToken cancellationToken);

    Task<int> CountUnreadAsync(string userId, CancellationToken cancellationToken);

    Task<bool> MarkAsReadAsync(Guid id, string userId, CancellationToken cancellationToken);

    Task EnsureAutomaticAlertsAsync(DateOnly today, int upcomingDays, CancellationToken cancellationToken);
}

public sealed record GetNotificationsQuery(string UserId, bool SoloNoLeidas = false)
    : IRequest<IReadOnlyList<NotificationDto>>;

public sealed class GetNotificationsQueryValidator : AbstractValidator<GetNotificationsQuery>
{
    public GetNotificationsQueryValidator() => RuleFor(query => query.UserId).NotEmpty().MaximumLength(256);
}

public sealed class GetNotificationsQueryHandler(INotificationRepository repository)
    : IRequestHandler<GetNotificationsQuery, IReadOnlyList<NotificationDto>>
{
    public async Task<IReadOnlyList<NotificationDto>> Handle(GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        await repository.EnsureAutomaticAlertsAsync(DateOnly.FromDateTime(DateTime.UtcNow), 30, cancellationToken);
        return await repository.GetForUserAsync(request.UserId, request.SoloNoLeidas, cancellationToken);
    }
}

public sealed record GetUnreadNotificationCountQuery(string UserId) : IRequest<int>;

public sealed class GetUnreadNotificationCountQueryValidator : AbstractValidator<GetUnreadNotificationCountQuery>
{
    public GetUnreadNotificationCountQueryValidator() => RuleFor(query => query.UserId).NotEmpty().MaximumLength(256);
}

public sealed class GetUnreadNotificationCountQueryHandler(INotificationRepository repository)
    : IRequestHandler<GetUnreadNotificationCountQuery, int>
{
    public async Task<int> Handle(GetUnreadNotificationCountQuery request, CancellationToken cancellationToken)
    {
        await repository.EnsureAutomaticAlertsAsync(DateOnly.FromDateTime(DateTime.UtcNow), 30, cancellationToken);
        return await repository.CountUnreadAsync(request.UserId, cancellationToken);
    }
}

public sealed record MarkNotificationReadCommand(Guid Id, string UserId) : IRequest<bool>;

public sealed class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    public MarkNotificationReadCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty().MaximumLength(256);
    }
}

public sealed class MarkNotificationReadCommandHandler(INotificationRepository repository)
    : IRequestHandler<MarkNotificationReadCommand, bool>
{
    public Task<bool> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken) =>
        repository.MarkAsReadAsync(request.Id, request.UserId, cancellationToken);
}