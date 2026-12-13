using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Ems.Web.Services;

public static class DialogServiceExtensions
{
    /// <summary>Shows a dialog and waits for it to close.</summary>
    /// <returns>Whatever the dialog closed with (<see langword="true"/> if nothing), or <see langword="null"/> if it was cancelled.</returns>
    public static async Task<object?> OpenAsync<TDialog>(
        this IDialogService dialogs, string title, DialogParameters? parameters = null, DialogOptions? options = null)
        where TDialog : IComponent
    {
        ArgumentNullException.ThrowIfNull(dialogs);

        var reference = await dialogs.ShowAsync<TDialog>(title, parameters ?? new DialogParameters(), options ?? new DialogOptions());
        var result = await reference.Result;
        return result is { Canceled: false } ? result.Data ?? true : null;
    }

    /// <summary>Asks the user to confirm before we do something that can't be undone.</summary>
    public static async Task<bool> ConfirmAsync(
        this IDialogService dialogs, string title, string message, string confirmText = "Delete", string cancelText = "Keep")
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        return await dialogs.ShowMessageBoxAsync(title, message, yesText: confirmText, cancelText: cancelText) == true;
    }
}
