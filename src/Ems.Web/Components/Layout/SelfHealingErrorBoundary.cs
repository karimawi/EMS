using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Ems.Web.Components.Layout;

/// <summary>
/// An error boundary that tries again by itself after a pause, for screens nobody stands in front of, like a lobby TV.
/// The error is logged and <see cref="ErrorBoundaryBase.ErrorContent"/> shows in the meantime, as with any boundary.
/// </summary>
public sealed class SelfHealingErrorBoundary : ErrorBoundary, IDisposable
{
    private CancellationTokenSource? _retry;

    /// <summary>How long to show the error before rendering the content again.</summary>
    [Parameter]
    public TimeSpan RetryAfter { get; set; } = TimeSpan.FromSeconds(10);

    protected override async Task OnErrorAsync(Exception exception)
    {
        await base.OnErrorAsync(exception);
        CancelRetry();
        _retry = new CancellationTokenSource();
        _ = RecoverLaterAsync(_retry.Token);
    }

    private async Task RecoverLaterAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(RetryAfter, cancellationToken);
            await InvokeAsync(Recover);
        }
        catch (OperationCanceledException)
        {
            // Someone moved on, or the screen closed, before it was time.
        }
    }

    private void CancelRetry()
    {
        _retry?.Cancel();
        _retry?.Dispose();
        _retry = null;
    }

    public void Dispose() => CancelRetry();
}
