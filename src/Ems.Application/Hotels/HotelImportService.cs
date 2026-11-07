using System.Globalization;
using Ems.Application.Abstractions;
using Ems.Application.Common;
using Ems.Application.Invites;
using Ems.Domain.Hotels;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ems.Application.Hotels;

public sealed record ImportFile(string Name, Stream Content);

public enum ImportRowStatus
{
    Ready,
    Duplicate,
    Invalid,
}

public sealed record HotelImportRow(string FileName, int LineNumber, HotelInput Hotel, ImportRowStatus Status, string? Problem);

public sealed record HotelImportPreview(IReadOnlyList<HotelImportRow> Rows, IReadOnlyList<string> FileErrors)
{
    public IEnumerable<HotelInput> ReadyHotels => Rows.Where(row => row.Status == ImportRowStatus.Ready).Select(row => row.Hotel);
}

/// <summary>
/// Imports hotels from CSV files. It's the in-app version of the SSIS package, with the same file format and the same
/// rule about skipping hotels we already have, plus a preview so nothing gets written before the user has seen it.
/// </summary>
public interface IHotelImportService
{
    Task<HotelImportPreview> PreviewAsync(IReadOnlyList<ImportFile> files, CancellationToken cancellationToken = default);

    /// <summary>Adds the hotels, skipping any name that exists by now, and returns how many went in.</summary>
    Task<Result<int>> ImportAsync(IReadOnlyCollection<HotelInput> hotels, CancellationToken cancellationToken = default);
}

internal sealed class HotelImportService(
    IEmsDbContextFactory dbFactory,
    IHotelCsvReader reader,
    IValidator<HotelInput> validator,
    IChangeNotifier notifier,
    IOptions<EventOptions> eventOptions,
    ILogger<HotelImportService> logger) : IHotelImportService
{
    public async Task<HotelImportPreview> PreviewAsync(IReadOnlyList<ImportFile> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);

        var rows = new List<HotelCsvRow>();
        var fileErrors = new List<string>();
        foreach (var file in files)
        {
            try
            {
                rows.AddRange(await reader.ReadAsync(file.Content, file.Name, cancellationToken));
            }
            catch (FormatException exception)
            {
                fileErrors.Add(exception.Message);
            }
        }

        var taken = await ExistingNamesAsync(cancellationToken);
        var preview = new List<HotelImportRow>(rows.Count);
        foreach (var row in rows)
        {
            preview.Add(await ClassifyAsync(row, taken, cancellationToken));
        }

        return new HotelImportPreview(preview, fileErrors);
    }

    public async Task<Result<int>> ImportAsync(IReadOnlyCollection<HotelInput> hotels, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hotels);

        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var taken = new HashSet<string>(await db.Hotels.Select(hotel => hotel.Name).ToListAsync(cancellationToken), StringComparer.OrdinalIgnoreCase);

        var added = 0;
        foreach (var input in hotels)
        {
            var phone = PhoneRules.Normalize(input.Phone, PhoneRules.RegionForDialCode(eventOptions.Value.CountryCode));
            var hotel = UnitOfWork.Apply(() => new Hotel(input.Name, input.City, input.Address, phone, input.Email, input.StarRating));
            if (hotel.IsSuccess && taken.Add(hotel.Value.Name))
            {
                db.Hotels.Add(hotel.Value);
                added++;
            }
        }

        if (added == 0)
        {
            return 0;
        }

        var saved = await db.TrySaveAsync(logger, cancellationToken);
        if (!saved.IsSuccess)
        {
            return saved.Error;
        }

        notifier.Publish(DataArea.Hotels);
        return added;
    }

    private async Task<HashSet<string>> ExistingNamesAsync(CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateAsync(cancellationToken);
        var names = await db.Hotels.Select(hotel => hotel.Name).ToListAsync(cancellationToken);
        return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Checks one line, and flags it as a duplicate if we already have the name or saw it earlier in the batch.</summary>
    private async Task<HotelImportRow> ClassifyAsync(HotelCsvRow row, HashSet<string> taken, CancellationToken cancellationToken)
    {
        var input = new HotelInput
        {
            Name = row.Name ?? string.Empty,
            City = row.City ?? string.Empty,
            Address = row.Address,
            Phone = row.Phone,
            Email = row.Email,
        };

        HotelImportRow Classified(ImportRowStatus status, string? problem = null) => new(row.FileName, row.LineNumber, input, status, problem);

        if (row.StarRating is not null)
        {
            if (!int.TryParse(row.StarRating, NumberStyles.None, CultureInfo.InvariantCulture, out var stars))
            {
                return Classified(ImportRowStatus.Invalid, $"Star rating \"{row.StarRating}\" is not a whole number.");
            }

            input.StarRating = stars;
        }

        var validation = await validator.ValidateAsync(input, cancellationToken);
        if (!validation.IsValid)
        {
            return Classified(ImportRowStatus.Invalid, validation.ToError().Message);
        }

        // The domain decides how names are normalized ("  Hilton   Cairo " is "Hilton Cairo"), so compare what it gives us.
        var hotel = new Hotel(input.Name, input.City, input.Address, input.Phone, input.Email, input.StarRating);
        return taken.Add(hotel.Name)
            ? Classified(ImportRowStatus.Ready)
            : Classified(ImportRowStatus.Duplicate, $"\"{hotel.Name}\" already exists or appears earlier in this import.");
    }
}
