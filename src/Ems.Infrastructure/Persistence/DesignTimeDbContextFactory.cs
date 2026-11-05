using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ems.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF Core tools (<c>dotnet ef migrations add</c>), so migrations can be generated without starting
/// the web host. Set EMS_DESIGN_CONNECTION to target another server; LocalDB is the default.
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
