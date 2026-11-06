namespace Ems.Application.Abstractions;

/// <summary>Which part of the data a change touched, so open screens only refresh what they're showing.</summary>
[Flags]
public enum DataArea
{
    None = 0,
    Hotels = 1,
    Participants = 2,
    Sectors = 4,
    Reservations = 8,
    All = Hotels | Participants | Sectors | Reservations,
}

public sealed class DataChangedEventArgs(DataArea area) : EventArgs
{
    public DataArea Area { get; } = area;
}

/// <summary>
/// Tells every connected session about changes once they're saved. Book a meeting in one browser and it drops out
/// of the options in every other browser straight away.
/// </summary>
public interface IChangeNotifier
{
    event EventHandler<DataChangedEventArgs>? Changed;

    void Publish(DataArea area);
}
