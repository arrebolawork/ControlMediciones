using FluentValidation;
using MediatR;
using ControlMediciones.Application.Security;

namespace ControlMediciones.Application.Users;

public sealed record UserSummary(string Id, string Email, string DisplayName, IReadOnlyCollection<string> Roles);

public sealed record UserAdministrationResult(bool Succeeded, UserSummary? User, IReadOnlyList<string> Errors);

public interface IUserAdministration
{
    Task<IReadOnlyList<UserSummary>> ListAsync(CancellationToken cancellationToken);

    Task<UserAdministrationResult> CreateAsync(CreateUserCommand command, CancellationToken cancellationToken);
}

public sealed record ListUsersQuery : IRequest<IReadOnlyList<UserSummary>>;

public sealed class ListUsersQueryHandler(IUserAdministration userAdministration)
    : IRequestHandler<ListUsersQuery, IReadOnlyList<UserSummary>>
{
    public Task<IReadOnlyList<UserSummary>> Handle(ListUsersQuery request, CancellationToken cancellationToken) =>
        userAdministration.ListAsync(cancellationToken);
}

public sealed record CreateUserCommand(string Email, string DisplayName, string Password, string Role)
    : IRequest<UserAdministrationResult>;

public sealed class CreateUserCommandHandler(IUserAdministration userAdministration)
    : IRequestHandler<CreateUserCommand, UserAdministrationResult>
{
    public Task<UserAdministrationResult> Handle(CreateUserCommand request, CancellationToken cancellationToken) =>
        userAdministration.CreateAsync(request, cancellationToken);
}

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(command => command.DisplayName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Password).MinimumLength(12).MaximumLength(128);
        RuleFor(command => command.Role).Must(role => RoleNames.All.Contains(role))
            .WithMessage("El rol indicado no está permitido.");
    }
}