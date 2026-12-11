using ControlMediciones.Application.Security;
using ControlMediciones.Persistence;
using ControlMediciones.Persistence.Identity;
using ControlMediciones.Server.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ControlMediciones.IntegrationTests;

public sealed class IdentityBootstrapTests
{
    [Fact]
    public async Task BootstrapCreatesConfiguredTestAdministratorWithoutDefaultCredentials()
    {
        const string email = "admin@controlmediciones.test";
        const string password = "TestAdmin-2026!";
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ControlMedicionesDbContext>(options => options.UseSqlite(connection));
        services.AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<ControlMedicionesDbContext>()
            .AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ControlMedicionesDbContext>()
                .Database.EnsureCreatedAsync();
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BootstrapAdmin:Email"] = email,
            ["BootstrapAdmin:Password"] = password,
            ["BootstrapAdmin:DisplayName"] = "Administrador de prueba"
        }).Build();
        using var loggerFactory = LoggerFactory.Create(_ => { });

        await IdentityInitializer.InitializeAsync(provider, configuration,
            loggerFactory.CreateLogger("IdentityBootstrapTest"), applyMigrations: false);

        await using var verificationScope = provider.CreateAsyncScope();
        var userManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);

        Assert.NotNull(admin);
        Assert.Equal("Administrador de prueba", admin.DisplayName);
        Assert.True(await userManager.CheckPasswordAsync(admin, password));
        Assert.True(await userManager.IsInRoleAsync(admin, RoleNames.Administrator));
    }
}