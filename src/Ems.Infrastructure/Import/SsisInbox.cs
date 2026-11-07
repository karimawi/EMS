using Ems.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace Ems.Infrastructure.Import;

/// <summary>The SSIS watch folder on disk. The package moves what it has loaded into an Archive folder inside it.</summary>
internal sealed class SsisInbox(IOptions<SsisOptions> options, TimeProvider clock) : ISsisInbox
{
    private const string PackageDefaultFolder = @"C:\EMS\Import\Hotels";

    public string? Location { get; } = Resolve(options.Value.WatchFolder);

    public IReadOnlyList<InboxFile> ListWaiting()
    {
        if (Location is null || !Directory.Exists(Location))
        {
            return [];
        }

        return
        [
            .. new DirectoryInfo(Location)
                .EnumerateFiles("*.csv", SearchOption.TopDirectoryOnly)
                .OrderBy(file => file.LastWriteTimeUtc)
                .Select(file => new InboxFile(file.Name, file.Length, file.LastWriteTimeUtc)),
        ];
    }

    public async Task<string> SaveAsync(string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        var folder = Location ?? throw new InvalidOperationException("There's no SSIS watch folder set up.");
        Directory.CreateDirectory(folder);

        // Keep the name people gave the file, minus anything that could point outside the folder.
        var name = Path.GetFileNameWithoutExtension(Path.GetFileName(fileName.Replace('\\', '/')));
        name = string.Concat(name.Where(character => !Path.GetInvalidFileNameChars().Contains(character) && character is not ('<' or '>' or ':' or '"' or '|' or '?' or '*'))).Trim('.', ' ');
        if (name.Length == 0)
        {
            name = $"hotels-{clock.GetUtcNow():yyyyMMdd-HHmmss}";
        }

        // FileMode.CreateNew never overwrites a file that's still waiting; the next free number does instead.
        for (var attempt = 1; ; attempt++)
        {
            var candidate = attempt == 1 ? $"{name}.csv" : $"{name}-{attempt}.csv";
            try
            {
                await using var stream = new FileStream(Path.Combine(folder, candidate), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await stream.WriteAsync(content, cancellationToken);
                return candidate;
            }
            catch (IOException) when (File.Exists(Path.Combine(folder, candidate)) && attempt < 100)
            {
            }
        }
    }

    private static string? Resolve(string? configured) =>
        !string.IsNullOrWhiteSpace(configured) ? Path.GetFullPath(configured)
        : OperatingSystem.IsWindows() ? PackageDefaultFolder
        : null;
}
