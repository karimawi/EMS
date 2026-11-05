using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Ems.Web.Services;

public static class DialogServiceExtensions
{
    /// <summary>Shows a dialog and waits for it.</summary>
    /// <returns>The data the dialog closed with (<see langword="true"/> if it had none), or <see langword="null"/> when cancelled.</returns>
    public static async Task<object?> OpenAsync<TDialog>(
        this IDialogService dialogs, string title, DialogParameters? parameters = null, DialogOptions? options = null)
        where TDialog : IComponent
    {
        ArgumentNullException.ThrowIfNull(dialogs);

        var reference = await dialogs.ShowAsync<TDialog>(title, parameters ?? new DialogParameters(), options ?? new DialogOptions());
        var result = await reference.Result;
        return result is { Canceled: false } ? result.Data ?? true : null;
    }

    /// <summary>Asks the user to confirm a destructive action.</summary>
    public static async Task<bool> ConfirmAsync(
        this IDialogService dialogs, string title, string message, string confirmText = "Delete", string cancelText = "Keep")
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        return await dialogs.ShowMessageBoxAsync(title, message, yesText: confirmText, cancelText: cancelText) == true;
    }
}
