using ControlMediciones.Application.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence.Identity;

public sealed class IdentityUserAdministration(UserManager<ApplicationUser> userManager) : IUserAdministration
{
    public async Task<IReadOnlyList<UserSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await userManager.Users.AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);
        var results = new List<UserSummary>(users.Count);

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            results.Add(ToSummary(user, roles));
        }

        return results;
    }

    public async Task<UserAdministrationResult> CreateAsync(CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = new ApplicationUser
        {
            UserName = command.Email.Trim(),
            Email = command.Email.Trim(),
            DisplayName = command.DisplayName.Trim()
        };

        var createResult = await userManager.CreateAsync(user, command.Password);
        if (!createResult.Succeeded)
        {
            return new UserAdministrationResult(false, null,
                createResult.Errors.Select(error => error.Description).ToArray());
        }

        var roleResult = await userManager.AddToRoleAsync(user, command.Role);
        if (!roleResult.Succeeded)
        {
            var errors = roleResult.Errors.Select(error => error.Description).ToArray();
            await userManager.DeleteAsync(user);
            return new UserAdministrationResult(false, null, errors);
        }

        return new UserAdministrationResult(true, ToSummary(user, [command.Role]), []);
    }

    private static UserSummary ToSummary(ApplicationUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.DisplayName, roles.ToArray());
}