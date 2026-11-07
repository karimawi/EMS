using Ems.Application.Common;
using Ems.Application.Invites;
using Ems.Application.Organizations;
using Ems.Domain.Participants;
using Ems.Domain.Scheduling;
using Ems.Domain.Sectors;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace Ems.Application.Participants;

public sealed record AvailabilitySummary(int SectorId, string SectorName, SectorIcon SectorIcon, TimeRange Time);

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
public sealed class ParticipantInput : IIconForm
{
    public string Name { get; set; } = string.Empty;

    public string Mobile { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Website { get; set; }

    public IconImage? UploadedIcon { get; set; }

    public bool UseDetectedIcon { get; set; }

    public List<AvailabilityInput> Availability { get; } = [];

    /// <summary>The version the form was loaded from. Saving fails if someone else changed the participant in the meantime.</summary>
    public Guid? ConcurrencyStamp { get; set; }
}

/// <summary>An existing participant loaded for editing, along with the icons they have saved.</summary>
public sealed record ParticipantForm(ParticipantInput Input, SavedIcons Icons);

/// <summary>One "interested in this sector on this day, between these times" row on the form.</summary>
public sealed class AvailabilityInput
{
    public int? SectorId { get; set; }

    public DateOnly? Day { get; set; }

    public TimeOnly? Start { get; set; }

    public TimeOnly? End { get; set; }
}

public sealed class ParticipantInputValidator : AbstractValidator<ParticipantInput>
{
    public ParticipantInputValidator(IOptions<EventOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var region = PhoneRules.RegionForDialCode(options.Value.CountryCode);

        RuleFor(input => input.Name).NotEmpty().WithMessage("Enter the name.").MaximumLength(Participant.NameMaxLength);
        RuleFor(input => input.Mobile).Custom((mobile, context) =>
        {
            if (PhoneRules.Check(mobile, region, mobile: true).Problem is { } problem)
            {
                context.AddFailure(problem);
            }
        });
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
        RuleFor(window => window.Day).NotNull().WithMessage("Choose a day.");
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
