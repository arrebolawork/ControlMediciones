using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ControlMediciones.Persistence;

public sealed class ControlMedicionesDbContextFactory : IDesignTimeDbContextFactory<ControlMedicionesDbContext>
{
    public ControlMedicionesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=ControlMediciones;Username=postgres";
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ControlMedicionesDbContext(options);
    }
}