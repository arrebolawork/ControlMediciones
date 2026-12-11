using ControlMediciones.Application.Security;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Server.Security;

public static class IdentityInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration,
        ILogger logger, bool applyMigrations, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ControlMedicionesDbContext>();
        if (applyMigrations)
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var roleName in RoleNames.All)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"No se pudo crear el rol {roleName}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
            }
        }

        var adminEmail = configuration["BootstrapAdmin:Email"];
        var adminPassword = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) && string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("No se configuró el usuario administrador inicial; no se creó ningún acceso predeterminado.");
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException("Configure BootstrapAdmin:Email y BootstrapAdmin:Password conjuntamente mediante secretos.");
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail.Trim(),
                Email = adminEmail.Trim(),
                DisplayName = configuration["BootstrapAdmin:DisplayName"]?.Trim() is { Length: > 0 } displayName
                    ? displayName
                    : "Administrador"
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException($"No se pudo crear el usuario administrador inicial: {string.Join(", ", createResult.Errors.Select(error => error.Code))}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, RoleNames.Administrator))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, RoleNames.Administrator);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException("No se pudo asignar el rol Administrador al usuario inicial.");
            }
        }
    }
}