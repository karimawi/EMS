using Ems.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Ems.Application.Organizations;

/// <summary>
/// Deletes icons that nobody points at any more. Replacing or dropping an icon leaves the old one behind, and sweeping
/// them up afterwards is simpler than chasing each one. It also tidies up anything an earlier failure left lying around.
/// </summary>
internal static class CompanyIconCleanup
{
    public static Task<int> DeleteUnusedAsync(IEmsDbContext db, CancellationToken cancellationToken) =>
        db.CompanyIcons
            .Where(icon => !db.Investors.Any(investor => investor.DetectedIconId == icon.Id || investor.CustomIconId == icon.Id)
                && !db.Presenters.Any(presenter => presenter.DetectedIconId == icon.Id || presenter.CustomIconId == icon.Id)
                && !db.Hotels.Any(hotel => hotel.DetectedIconId == icon.Id || hotel.CustomIconId == icon.Id))
            .ExecuteDeleteAsync(cancellationToken);
}
