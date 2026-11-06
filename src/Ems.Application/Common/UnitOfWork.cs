using Ems.Application.Abstractions;
using Ems.Domain.Common;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ems.Application.Common;

/// <summary>Turns the ways a write can fail into <see cref="Result"/> values before they leave the application layer.</summary>
internal static partial class UnitOfWork
{
    /// <summary>Saves the changes. If we lost a race (a concurrency token or a unique index), the user gets a conflict they can act on.</summary>
    public static async Task<Result> TrySaveAsync(this IEmsDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            LogConcurrencyConflict(logger, exception);
            return Error.Conflict("Someone else changed this record while you were working on it. Refresh and try again.");
        }
        catch (DbUpdateException exception)
        {
            LogWriteConflict(logger, exception);
            return Error.Conflict("The change clashes with data saved in the meantime (for example a duplicate name or a booked slot). Refresh and try again.");
        }
    }

    /// <summary>Runs a domain operation and turns a broken rule into a validation error.</summary>
    public static Result Apply(Action operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            operation();
            return Result.Success();
        }
        catch (DomainException exception)
        {
            return Error.Validation(exception.Message);
        }
    }

    /// <inheritdoc cref="Apply(Action)"/>
    public static Result<T> Apply<T>(Func<T> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            return operation();
        }
        catch (DomainException exception)
        {
            return Error.Validation(exception.Message);
        }
    }

    public static Error ToError(this ValidationResult validation) =>
        Error.Validation(string.Join(" ", validation.Errors.Select(failure => failure.ErrorMessage).Distinct()));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Optimistic concurrency conflict while saving.")]
    private static partial void LogConcurrencyConflict(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database rejected a write (constraint or concurrent change).")]
    private static partial void LogWriteConflict(ILogger logger, Exception exception);
}
