using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Ems.Infrastructure.Persistence;

/// <summary>Stores <see cref="DateTime"/> values as UTC and marks them as UTC when they are read back.</summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
