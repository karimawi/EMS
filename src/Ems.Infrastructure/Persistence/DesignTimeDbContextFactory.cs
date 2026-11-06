using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ems.Infrastructure.Persistence;

/// <summary>
/// Only the EF Core tools use this (<c>dotnet ef migrations add</c>), so we can create migrations without starting
/// the web host. It points at LocalDB unless you set EMS_DESIGN_CONNECTION.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EmsDbContext>
{
    private const string LocalDb = @"Server=(localdb)\MSSQLLocalDB;Database=EMS;Trusted_Connection=True;MultipleActiveResultSets=False";

    public EmsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("EMS_DESIGN_CONNECTION") ?? LocalDb;
        var options = new DbContextOptionsBuilder<EmsDbContext>().UseSqlServer(connectionString).Options;
        return new EmsDbContext(options);
    }
}
