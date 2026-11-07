using Ems.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace Ems.Infrastructure.Import;

/// <summary>The SSIS watch folders on disk. Each package moves what it has loaded into an Archive folder inside its own.</summary>
internal sealed class SsisInbox(IOptions<SsisOptions> options, TimeProvider clock) : ISsisInbox
{
    private readonly string? _hotels = Resolve(options.Value.WatchFolder, @"C:\EMS\Import\Hotels");
    private readonly string? _participants = Resolve(options.Value.ParticipantWatchFolder, @"C:\EMS\Import\Participants");

    public string? LocationOf(IngestionKind kind) => kind == IngestionKind.Participants ? _participants : _hotels;

    public IReadOnlyList<InboxFile> ListWaiting(IngestionKind kind)
    {
        if (LocationOf(kind) is not { } location || !Directory.Exists(location))
        {
            return [];
        }

        return
        [
            .. new DirectoryInfo(location)
                .EnumerateFiles("*.csv", SearchOption.TopDirectoryOnly)
                .OrderBy(file => file.LastWriteTimeUtc)
                .ThenBy(file => file.Name, StringComparer.OrdinalIgnoreCase) // files saved in the same instant
                .Select(file => new InboxFile(file.Name, file.Length, file.LastWriteTimeUtc)),
        ];
    }

    public async Task<string> SaveAsync(IngestionKind kind, string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        var folder = LocationOf(kind) ?? throw new InvalidOperationException("There's no SSIS watch folder set up.");
        Directory.CreateDirectory(folder);

        // Keep the name people gave the file, minus anything that could point outside the folder.
        var name = Path.GetFileNameWithoutExtension(Path.GetFileName(fileName.Replace('\\', '/')));
        name = string.Concat(name.Where(character => !Path.GetInvalidFileNameChars().Contains(character) && character is not ('<' or '>' or ':' or '"' or '|' or '?' or '*'))).Trim('.', ' ');
        if (name.Length == 0)
        {
            name = $"{kind.ToString().ToLowerInvariant()}-{clock.GetUtcNow():yyyyMMdd-HHmmss}";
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

    public bool Remove(IngestionKind kind, string fileName)
    {
        if (LocationOf(kind) is not { } location || !Directory.Exists(location))
        {
            return false;
        }

        // Only a file the folder lists itself, by its exact name: no name can reach outside the folder or into Archive.
        var file = new DirectoryInfo(location)
            .EnumerateFiles("*.csv", SearchOption.TopDirectoryOnly)
            .FirstOrDefault(candidate => string.Equals(candidate.Name, fileName, StringComparison.Ordinal));
        if (file is null)
        {
            return false;
        }

        file.Delete();
        return true;
    }

    private static string? Resolve(string? configured, string packageDefault) =>
        !string.IsNullOrWhiteSpace(configured) ? Path.GetFullPath(configured)
        : OperatingSystem.IsWindows() ? packageDefault
        : null;
}
