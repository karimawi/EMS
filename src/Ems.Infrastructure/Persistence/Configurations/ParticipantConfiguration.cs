using Ems.Domain.Participants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ems.Infrastructure.Persistence.Configurations;

/// <summary>
/// Investors and presenters share this mapping, but each gets its own tables (Investors + InvestorAvailability,
/// Presenters + PresenterAvailability). That way a reservation's foreign keys can only point at the right kind.
/// </summary>
internal abstract class ParticipantConfiguration<TParticipant>(string entityName) : IEntityTypeConfiguration<TParticipant>
    where TParticipant : Participant
{
    public void Configure(EntityTypeBuilder<TParticipant> builder)
    {
        builder.ToTable($"{entityName}s");

        builder.Property(participant => participant.Name).HasMaxLength(Participant.NameMaxLength);
        builder.Property(participant => participant.Mobile).HasMaxLength(Participant.MobileMaxLength).IsUnicode(false);
        builder.Property(participant => participant.Email).HasMaxLength(Participant.EmailMaxLength);
        builder.Property(participant => participant.Website).HasMaxLength(WebAddress.MaxLength);
        builder.Property(participant => participant.ConcurrencyStamp).IsConcurrencyToken();

        builder.HasIndex(participant => participant.Name).IsUnique();

        builder.Ignore(participant => participant.Windows);
        builder.Ignore(participant => participant.IconId);

        // Icons live in a table of their own, so loading a participant never drags the images along. The participant
        // just points at them, and the cleanup deletes the ones nobody points at any more.
        builder.HasOne<CompanyIcon>().WithMany().HasForeignKey(participant => participant.DetectedIconId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CompanyIcon>().WithMany().HasForeignKey(participant => participant.CustomIconId).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(participant => participant.Availability, availability =>
        {
            var table = $"{entityName}Availability";
            availability.ToTable(table, t => t.HasCheckConstraint($"CK_{table}_TimeRange", "[StartTime] < [EndTime]"));
            availability.WithOwner().HasForeignKey($"{entityName}Id");
            availability.HasKey(window => window.Id);
            availability.Ignore(window => window.Window);
            availability.HasOne(window => window.Sector)
                .WithMany()
                .HasForeignKey(window => window.SectorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

internal sealed class InvestorConfiguration() : ParticipantConfiguration<Investor>(nameof(Investor));

internal sealed class PresenterConfiguration() : ParticipantConfiguration<Presenter>(nameof(Presenter));
