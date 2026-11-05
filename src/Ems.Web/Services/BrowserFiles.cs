using Microsoft.JSInterop;

namespace Ems.Web.Services;

/// <summary>Downloads and printing, the two things the server cannot do without the browser's help.</summary>
public sealed class BrowserFiles(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    public async Task DownloadAsync(string fileName, byte[] content)
    {
        var module = await ModuleAsync();
        using var stream = new MemoryStream(content);
        using var reference = new DotNetStreamReference(stream);
        await module.InvokeVoidAsync("download", fileName, reference);
    }

    public async Task PrintAsync() => await (await ModuleAsync()).InvokeVoidAsync("print");

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The circuit is gone and the browser has already released the module.
        }
    }

    private async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/files.js");
}
