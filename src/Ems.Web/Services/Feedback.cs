using Ems.Application.Common;
using MudBlazor;

namespace Ems.Web.Services;

/// <summary>Turns use-case results into snackbars, so every screen reports outcomes the same way.</summary>
public sealed class Feedback(ISnackbar snackbar)
{
    /// <summary>Shows the error of a failed result, or <paramref name="successMessage"/> for a successful one.</summary>
    /// <returns>Whether the result was a success.</returns>
    public bool Report(Result result, string? successMessage = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsSuccess)
        {
            if (successMessage is not null)
            {
                Success(successMessage);
            }

            return true;
        }

        snackbar.Add(result.Error.Message, result.Error.Kind == ErrorKind.Validation ? Severity.Error : Severity.Warning);
        return false;
    }

    public void Success(string message) => snackbar.Add(message, Severity.Success);

    public void Info(string message) => snackbar.Add(message, Severity.Info);

    public void Warning(string message) => snackbar.Add(message, Severity.Warning);
}
