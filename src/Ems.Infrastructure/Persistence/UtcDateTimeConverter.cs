using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ems.Infrastructure.Persistence;

/// <summary>Stores <see cref="DateTime"/> values in UTC and marks them as UTC when we read them back.</summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
