using Ems.Application.Abstractions;

namespace Ems.Infrastructure.Messaging;

/// <summary>
/// Passes changes on to every circuit running on this server. If we ever run more than one server, this gets swapped
/// for a backplane (SignalR or Redis pub/sub) behind the same interface.
/// </summary>
internal sealed class InProcessChangeNotifier : IChangeNotifier
{
    public event EventHandler<DataChangedEventArgs>? Changed;

    public void Publish(DataArea area) => Changed?.Invoke(this, new DataChangedEventArgs(area));
}
