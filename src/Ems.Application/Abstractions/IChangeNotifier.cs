namespace Ems.Application.Abstractions;

/// <summary>The part of the model a change touched, so open screens refresh only what they show.</summary>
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
/// Broadcasts committed changes to every connected session, so a meeting booked in one browser immediately
/// disappears from the options shown in another.
/// </summary>
public interface IChangeNotifier
{
    event EventHandler<DataChangedEventArgs>? Changed;

    void Publish(DataArea area);
}
