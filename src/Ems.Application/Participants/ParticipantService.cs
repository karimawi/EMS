using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Application.Invites;
using Ems.Application.Organizations;
using Ems.Application.Scheduling;
using Ems.Domain.Participants;
using Ems.Domain.Reservations;
using Ems.Domain.Scheduling;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ems.Application.Participants;

/// <summary>Registers and looks after investors or presenters. The same implementation serves both roles.</summary>
public interface IParticipantService<TParticipant>
    where TParticipant : Participant
{
    Task<IReadOnlyList<ParticipantSummary>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>The participant loaded into a form for editing, or <see langword="null"/> if they don't exist.</summary>
    Task<ParticipantForm?> GetForEditAsync(int participantId, CancellationToken cancellationToken = default);

    /// <summary>Registers the participant, and pulls their icon from their website if they gave one.</summary>
    Task<Result<int>> CreateAsync(ParticipantInput input, CancellationToken cancellationToken = default);

    /// <summary>Saves the form. It fails if someone changed the participant after the form was loaded, or if a confirmed meeting wouldn't fit the new availability.</summary>
    Task<Result> UpdateAsync(int participantId, ParticipantInput input, CancellationToken cancellationToken = default);

    /// <summary>Deletes the participant, as long as they have no confirmed meetings.</summary>
    Task<Result> DeleteAsync(int participantId, CancellationToken cancellationToken = default);
}

internal sealed class ParticipantService<TParticipant>(
    IEmsDbContextFactory dbFactory,
    IValidator<ParticipantInput> validator,
    IWebsiteIconFinder iconFinder,
    IChangeNotifier notifier,
    TimeProvider clock,
    IOptions<EventOptions> eventOptions,
    ILogger<ParticipantService<TParticipant>> logger) : IParticipantService<TParticipant>
    where TParticipant : Participant, IParticipantRole<TParticipant>
{
    private static readonly string Role = typeof(TParticipant).Name;

    public async Task<IReadOnlyList<ParticipantSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        return await db.Set<TParticipant>()
            .OrderBy(participant => participant.Name)
            .Select(participant => new ParticipantSummary(
                participant.Id,
                participant.Name,
                participant.Mobile,
                participant.Email,
                participant.Website,
                participant.CustomIconId ?? participant.DetectedIconId,
                participant.Availability
                    .OrderBy(window => window.Date)
                    .ThenBy(window => window.Sector.Name)
                    .ThenBy(window => window.StartTime)
                    .Select(window => new AvailabilitySummary(
                        window.SectorId, window.Sector.Name, window.Sector.Icon, new TimeRange(window.Date, window.StartTime, window.EndTime)))
                    .ToList(),
                participant.Reservations.Count(reservation => reservation.Status == ReservationStatus.Confirmed)))
            .ToListAsync(cancellationToken);
    }

    public async Task<ParticipantForm?> GetForEditAsync(int participantId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var participant = await db.Set<TParticipant>()
            .AsNoTracking()
            .SingleOrDefaultAsync(participant => participant.Id == participantId, cancellationToken);
        if (participant is null)
        {
            return null;
        }

        var input = new ParticipantInput
        {
            Name = participant.Name,
            Mobile = participant.Mobile,
            Email = participant.Email,
            Website = participant.Website,
            ConcurrencyStamp = participant.ConcurrencyStamp,
        };
        input.Availability.AddRange(participant.Availability
            .OrderBy(window => window.Date)
            .ThenBy(window => window.StartTime)
            .Select(window => new AvailabilityInput { SectorId = window.SectorId, Day = window.Date, Start = window.StartTime, End = window.EndTime }));

        return new ParticipantForm(input, await SavedIconsQuery.LoadAsync(db, participant, cancellationToken));
    }

    public async Task<Result<int>> CreateAsync(ParticipantInput input, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var participant = TParticipant.Create(input.Name, Mobile(input), input.Email, input.Website);

        var checkedInput = await CheckReferencesAsync(db, participant, participantId: null, input, cancellationToken);
        if (!checkedInput.IsSuccess)
        {
            return checkedInput.Error;
        }

        var applied = UnitOfWork.Apply(() => participant.SetAvailability(ToWindows(input), confirmedMeetings: []));
        if (!applied.IsSuccess)
        {
            return applied.Error;
        }

        // The icon comes last, because looking at their website is the slow part.
        var icons = await OrganizationIcons.ApplyAsync(db, participant, input, iconFinder, Now, cancellationToken);
        if (!icons.IsSuccess)
        {
            return icons.Error;
        }

        db.Set<TParticipant>().Add(participant);
        var saved = await SaveAsync(db, DataArea.Participants, cancellationToken);
        return saved.IsSuccess ? participant.Id : saved.Error;
    }

    public async Task<Result> UpdateAsync(int participantId, ParticipantInput input, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return validation.ToError();
        }

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var participants = db.Set<TParticipant>();
        var participant = await participants.SingleOrDefaultAsync(participant => participant.Id == participantId, cancellationToken);
        if (participant is null)
        {
            return Error.NotFound($"{Role} #{participantId}");
        }

        if (input.ConcurrencyStamp is { } loadedStamp)
        {
            // Compare against the version the user was editing, not the one we just read, or we'd miss lost updates.
            db.Entry(participant).Property(entity => entity.ConcurrencyStamp).OriginalValue = loadedStamp;
        }

        participant.UpdateContact(input.Name, Mobile(input), input.Email, input.Website);
        var checkedInput = await CheckReferencesAsync(db, participant, participantId, input, cancellationToken);
        if (!checkedInput.IsSuccess)
        {
            return checkedInput;
        }

        var agenda = (await AgendaQueries.LoadAsync(participants.Where(entity => entity.Id == participantId), cancellationToken)).Single();
        var applied = UnitOfWork.Apply(() => participant.SetAvailability(ToWindows(input), agenda.Meetings));
        if (!applied.IsSuccess)
        {
            return applied;
        }

        var icons = await OrganizationIcons.ApplyAsync(db, participant, input, iconFinder, Now, cancellationToken);
        return icons.IsSuccess ? await SaveAsync(db, DataArea.Participants, cancellationToken) : icons;
    }

    public async Task<Result> DeleteAsync(int participantId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var participants = db.Set<TParticipant>();
        var participant = await participants.SingleOrDefaultAsync(participant => participant.Id == participantId, cancellationToken);
        if (participant is null)
        {
            return Error.NotFound($"{Role} #{participantId}");
        }

        var history = await participants
            .Where(entity => entity.Id == participantId)
            .SelectMany(entity => entity.Reservations)
            .ToListAsync(cancellationToken);
        var confirmed = history.Count(reservation => reservation.Status == ReservationStatus.Confirmed);
        if (confirmed > 0)
        {
            return Error.Conflict($"{participant.Name} has {confirmed} confirmed meeting(s). Cancel them before deleting.");
        }

        db.Reservations.RemoveRange(history);
        participants.Remove(participant);
        return await SaveAsync(db, DataArea.Participants | DataArea.Reservations, cancellationToken);
    }

    private static IEnumerable<SectorWindow> ToWindows(ParticipantInput input) =>
        input.Availability.Select(window => new SectorWindow(
            window.SectorId!.Value, new TimeRange(window.Day!.Value, window.Start!.Value, window.End!.Value)));

    /// <summary>Checks the things the validator can't: that the name is free and every chosen sector still exists.</summary>
    private static async Task<Result> CheckReferencesAsync(
        IEmsDbContext db, TParticipant participant, int? participantId, ParticipantInput input, CancellationToken cancellationToken)
    {
        if (await db.Set<TParticipant>().AnyAsync(other => other.Id != participantId && other.Name == participant.Name, cancellationToken))
        {
            return Error.Conflict($"{Role} \"{participant.Name}\" is already registered.");
        }

        var sectorIds = input.Availability.Select(window => window.SectorId!.Value).Distinct().ToList();
        var known = await db.Sectors.CountAsync(sector => sectorIds.Contains(sector.Id), cancellationToken);
        return known == sectorIds.Count
            ? Result.Success()
            : Error.Conflict("One of the chosen sectors no longer exists. Refresh and choose again.");
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // Stored in E.164 form, like +201001234567, whatever way it was typed.
    private string Mobile(ParticipantInput input) =>
        PhoneRules.Normalize(input.Mobile, PhoneRules.RegionForDialCode(eventOptions.Value.CountryCode)) ?? string.Empty;

    private async Task<Result> SaveAsync(IEmsDbContext db, DataArea area, CancellationToken cancellationToken)
    {
        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (saved.IsSuccess)
        {
            await CompanyIconCleanup.DeleteUnusedAsync(db, cancellationToken);
            notifier.Publish(area);
        }

        return saved;
    }
}
