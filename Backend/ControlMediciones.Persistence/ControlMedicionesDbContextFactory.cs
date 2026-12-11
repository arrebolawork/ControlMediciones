using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ControlMediciones.Persistence;

public sealed class ControlMedicionesDbContextFactory : IDesignTimeDbContextFactory<ControlMedicionesDbContext>
{
    public ControlMedicionesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=ControlMediciones;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<ControlMedicionesDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ControlMedicionesDbContext(options);
    }
}