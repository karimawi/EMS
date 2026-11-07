using Ems.Application.Invites;
using Ems.Application.Organizations;
using Ems.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ems.Web;

/// <summary>
/// <c>ems-demo clear|load|save|status</c> in Docker, or <c>dotnet Ems.Web.dll demo …</c>: manages the demo data
/// from a terminal, then exits without starting the web server.
/// </summary>
internal static class DemoCommand
{
    private const string Usage = """
        Usage: ems-demo <command>

          clear    Move everything into an archive schema and leave the database empty for the real event.
          load     Fill an empty database with the saved demo, or the built-in sample event if none was saved.
          save     Save what's in the database now as the demo, for load to bring back.
          status   Show what's in the database, the saved demo and the archives.
        """;

    public static bool IsDemoCommand(string[] args) => args is ["demo", ..];

    public static async Task<int> RunAsync(IServiceProvider services, string[] args)
    {
        if (args is not ["demo", var command] || command is not ("clear" or "load" or "save" or "status"))
        {
            Console.WriteLine(Usage);
            return 2;
        }

        // The schema has to be current before data moves around. Seeding stays with the web app.
        var factory = services.GetRequiredService<IDbContextFactory<EmsDbContext>>();
        await using (var migrate = await factory.CreateDbContextAsync())
        {
            await migrate.Database.MigrateAsync();
        }

        await using var db = await factory.CreateDbContextAsync();
        var nowUtc = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
        var report = command switch
        {
            "clear" => await DemoData.ClearAsync(db, nowUtc),
            "load" => await DemoData.LoadAsync(db, services.GetRequiredService<EventCalendar>().FirstDay, nowUtc),
            "save" => await DemoData.SaveAsync(db, nowUtc),
            _ => await DemoData.StatusAsync(db),
        };

        foreach (var line in report.Lines)
        {
            Console.WriteLine(line);
        }

        // Loaded companies have websites but no icons yet: fetch them now, like saving each form would have.
        if (report.Succeeded && command == "load")
        {
            Console.WriteLine("Fetching the hotels' and companies' icons from their websites…");
            var filled = await services.GetRequiredService<ICompanyIconBackfill>().FillMissingAsync();
            Console.WriteLine(filled > 0
                ? $"Found icons for {filled} of them."
                : "No new icons this time; the app keeps trying in the background.");
        }

        if (report.Succeeded && command is "clear" or "load")
        {
            Console.WriteLine("Reload any open pages to see the change.");
        }

        return report.Succeeded ? 0 : 1;
    }
}
