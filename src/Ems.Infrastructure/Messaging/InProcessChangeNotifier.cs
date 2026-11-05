using Ems.Application.Abstractions;

namespace Ems.Infrastructure.Messaging;

/// <summary>
/// Fans changes out to every circuit hosted by this server. A web farm would swap this for a backplane
/// (SignalR, Redis pub/sub) behind the same interface.
/// </summary>
internal sealed class InProcessChangeNotifier : IChangeNotifier
{
    public event EventHandler<DataChangedEventArgs>? Changed;

    public void Publish(DataArea area) => Changed?.Invoke(this, new DataChangedEventArgs(area));
}
