using ControlMediciones.Application.Users;
using ControlMediciones.Application.Inspections;
using ControlMediciones.Application.Notifications;
using ControlMediciones.Application.Reporting;
using ControlMediciones.Application.Works;
using ControlMediciones.Persistence.Identity;
using ControlMediciones.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ControlMediciones.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection mediante secretos o variables de entorno.");
        }

        services.AddDbContext<ControlMedicionesDbContext>(options => options.UseNpgsql(connectionString));
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<ControlMedicionesDbContext>()
            .AddDefaultTokenProviders();
        services.AddScoped<IUserAdministration, IdentityUserAdministration>();
        services.AddScoped<IObrasRepository, ObrasRepository>();
        services.AddScoped<IObraEstructuraRepository, ObraEstructuraRepository>();
        services.AddScoped<IResidentialRepository, ResidentialRepository>();
        services.AddScoped<IPuestaMarchaRepository, PuestaMarchaRepository>();
        services.AddScoped<INotasObraRepository, NotasObraRepository>();
        services.AddScoped<INormativaRepository, NormativaRepository>();
        services.AddScoped<IInspectionRepository, InspectionRepository>();
        services.AddScoped<IReportingRepository, ReportingRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();

        return services;
    }
}
