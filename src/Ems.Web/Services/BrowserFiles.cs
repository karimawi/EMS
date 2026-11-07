using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Ems.Web.Services;

/// <summary>Downloads, pictures and printing: the things the server can't do without the browser's help.</summary>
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

    /// <summary>Saves an element as a PNG, drawn at <paramref name="width"/> pixels across whatever the screen size.</summary>
    public async Task SaveImageAsync(ElementReference element, string fileName, int width) =>
        await (await ModuleAsync()).InvokeVoidAsync("saveImage", element, fileName, width);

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
            // The circuit's already gone, and the browser has let go of the module by now.
        }
    }

    private async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/files.js");
}
