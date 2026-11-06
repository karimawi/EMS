using System.Diagnostics.CodeAnalysis;

namespace Ems.Application.Common;

public enum ErrorKind
{
    /// <summary>The input breaks a business rule. The user can fix it and try again.</summary>
    Validation,

    /// <summary>The record doesn't exist, or doesn't any more.</summary>
    NotFound,

    /// <summary>The change clashes with the current data, usually because someone else got there first.</summary>
    Conflict,
}

/// <summary>A failure we expected, with a message that's fine to show the user.</summary>
[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "C#-only code base; 'Error' is the domain term.")]
public sealed record Error(ErrorKind Kind, string Message)
{
    public static Error Validation(string message) => new(ErrorKind.Validation, message);

    public static Error NotFound(string what) => new(ErrorKind.NotFound, $"{what} was not found. It may have been deleted.");

    public static Error Conflict(string message) => new(ErrorKind.Conflict, message);
}

/// <summary>How a use case went: either it worked, or there's an <see cref="Common.Error"/> saying why it didn't.</summary>
/// <remarks>Failures we expect come back as values. Exceptions are for bugs and infrastructure trouble.</remarks>
public class Result
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(Error error) => new(error ?? throw new ArgumentNullException(nameof(error)));

    public static Result<T> Success<T>(T value) => new(value);

    public static Result<T> Failure<T>(Error error) => new(error ?? throw new ArgumentNullException(nameof(error)));

    public static implicit operator Result(Error error) => Failure(error);
}

/// <inheritdoc cref="Result"/>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T value)
        : base(null) => _value = value;

    internal Result(Error error)
        : base(error)
    {
    }

    /// <exception cref="InvalidOperationException">The result is a failure.</exception>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"A failed result has no value: {Error.Message}");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error ?? throw new ArgumentNullException(nameof(error)));
}
