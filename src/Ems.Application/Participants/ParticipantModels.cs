using Ems.Application.Common;
using Ems.Domain.Participants;
using Ems.Domain.Scheduling;
using FluentValidation;

namespace Ems.Application.Participants;

public sealed record AvailabilitySummary(int SectorId, string SectorName, TimeRange Time);

public sealed record ParticipantSummary(
    int Id,
    string Name,
    string Mobile,
    string? Email,
    string? Website,
    Guid? IconId,
    IReadOnlyList<AvailabilitySummary> Availability,
    int MeetingCount)
{
    public IEnumerable<string> SectorNames => Availability.Select(window => window.SectorName).Distinct();
}

/// <summary>What the investor and presenter forms edit.</summary>
public sealed class ParticipantInput
{
    public string Name { get; set; } = string.Empty;

    public string Mobile { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Website { get; set; }

    /// <summary>An icon the user uploaded in this form. It replaces any icon they uploaded before.</summary>
    public IconImage? UploadedIcon { get; set; }

    /// <summary>Set when the user hits Reset: drop their own icon and go back to the one from the website.</summary>
    public bool UseDetectedIcon { get; set; }

    public List<AvailabilityInput> Availability { get; } = [];

    /// <summary>The version the form was loaded from. Saving fails if someone else changed the participant in the meantime.</summary>
    public Guid? ConcurrencyStamp { get; set; }
}

/// <summary>
/// An existing participant loaded for editing, plus the icons they have saved, so the editor can show them without
/// sending the images back and forth.
/// </summary>
/// <param name="Input">The form, filled in with what's saved.</param>
/// <param name="DetectedIconId">The icon we found on their website, if any.</param>
/// <param name="DetectedIconSource">The address we found that icon at.</param>
/// <param name="CustomIconId">The icon somebody uploaded for them, if any.</param>
public sealed record ParticipantForm(ParticipantInput Input, Guid? DetectedIconId, string? DetectedIconSource, Guid? CustomIconId);

/// <summary>One "interested in this sector between these times" row on the form.</summary>
public sealed class AvailabilityInput
{
    public int? SectorId { get; set; }

    public TimeOnly? Start { get; set; }

    public TimeOnly? End { get; set; }
}

public sealed class ParticipantInputValidator : AbstractValidator<ParticipantInput>
{
    public ParticipantInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().MaximumLength(Participant.NameMaxLength);
        RuleFor(input => input.Mobile)
            .NotEmpty()
            .Must(ContactRules.IsValidPhone).WithMessage(ContactRules.PhoneHint);
        RuleFor(input => input.Email)
            .EmailAddress().MaximumLength(Participant.EmailMaxLength)
            .When(input => !string.IsNullOrWhiteSpace(input.Email));
        RuleFor(input => input.Website)
            .Must(ContactRules.IsValidWebsite).WithMessage(ContactRules.WebsiteHint)
            .When(input => !string.IsNullOrWhiteSpace(input.Website));
        RuleFor(input => input.Availability)
            .NotEmpty().WithMessage("Add at least one sector together with the times to meet about it.");
        RuleForEach(input => input.Availability).SetValidator(new AvailabilityInputValidator());
    }
}

public sealed class AvailabilityInputValidator : AbstractValidator<AvailabilityInput>
{
    public AvailabilityInputValidator()
    {
        RuleFor(window => window.SectorId).NotNull().WithMessage("Choose a sector.");
        RuleFor(window => window.Start).NotNull().WithMessage("Choose a start time.");
        RuleFor(window => window.End)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Choose an end time.")
            .GreaterThan(window => window.Start).WithMessage("The end time must be after the start time.")
            .When(window => window.Start.HasValue, ApplyConditionTo.CurrentValidator)
            .Must((window, end) => end!.Value - window.Start!.Value >= MeetingPolicy.Duration)
            .WithMessage($"Allow at least {MeetingPolicy.Duration.TotalMinutes:0} minutes: the length of one meeting.")
            .When(window => window.Start.HasValue, ApplyConditionTo.CurrentValidator);
    }
}
