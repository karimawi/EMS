using Ems.Application.Abstractions;

namespace Ems.Demo.Services;

/// <summary>
/// There's no SSIS in a browser, so files dropped for it wait in the page's memory, where nothing will ever load them.
/// They show up as waiting and can be removed, like files in the real watch folder.
/// </summary>
public sealed class DemoSsisInbox(TimeProvider clock) : ISsisInbox
{
    private readonly Dictionary<IngestionKind, List<InboxFile>> _waiting = new()
    {
        [IngestionKind.Hotels] = [],
        [IngestionKind.Participants] = [],
    };

    public string? LocationOf(IngestionKind kind) =>
        "a list in this page (the demo has no SSIS to load it)";

    public IReadOnlyList<InboxFile> ListWaiting(IngestionKind kind) => [.. _waiting[kind]];

    public Task<string> SaveAsync(IngestionKind kind, string fileName, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        var waiting = _waiting[kind];
        var name = Path.GetFileNameWithoutExtension(Path.GetFileName(fileName.Replace('\\', '/')));
        if (name.Length == 0)
        {
            name = kind.ToString().ToLowerInvariant();
        }

        var saved = Enumerable.Range(1, int.MaxValue)
            .Select(attempt => attempt == 1 ? $"{name}.csv" : $"{name}-{attempt}.csv")
            .First(candidate => !waiting.Exists(file => string.Equals(file.Name, candidate, StringComparison.OrdinalIgnoreCase)));
        waiting.Add(new InboxFile(saved, content.Length, clock.GetUtcNow().UtcDateTime));
        return Task.FromResult(saved);
    }

    public bool Remove(IngestionKind kind, string fileName) =>
        _waiting[kind].RemoveAll(file => string.Equals(file.Name, fileName, StringComparison.Ordinal)) > 0;
}
