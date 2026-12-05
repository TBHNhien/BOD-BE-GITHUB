using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.EntityFrameworkCore.Converters;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class UtcKindOnReadConverter() : ValueConverter<DateTime, DateTime>(
    toProvider => toProvider,
    fromProvider => DateTime.SpecifyKind(fromProvider, DateTimeKind.Utc)
);

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class NullableUtcKindOnReadConverter() : ValueConverter<DateTime?, DateTime?>(
    toProvider => toProvider,
    fromProvider => fromProvider.HasValue ? DateTime.SpecifyKind(fromProvider.Value, DateTimeKind.Utc) : null
);