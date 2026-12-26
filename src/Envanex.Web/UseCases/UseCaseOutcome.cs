using System.Diagnostics.CodeAnalysis;
using Envanex.Domain.Common;

namespace Envanex.Web.UseCases;

/// <summary>How a call that a component made through <see cref="UseCaseInvoker"/> ended.</summary>
public enum UseCaseStatus
{
    /// <summary>The use case answered, and <see cref="UseCaseOutcome{T}.Value"/> holds the answer.</summary>
    Succeeded,

    /// <summary>The use case refused, and <see cref="UseCaseOutcome{T}.Error"/> says why.</summary>
    Failed,

    /// <summary>Nobody is signed in any more. The use case did not run.</summary>
    SignedOut,

    /// <summary>The user is signed in and may not do this. The use case did not run.</summary>
    Forbidden,

    /// <summary>The database failed or did not answer in time. Trying again may help.</summary>
    Unavailable,
}

/// <summary>
/// The answer to one call. A page has to tell these cases apart: a list without rows, a list that could
/// not be read and a session that has ended ask for different sentences.
/// </summary>
public sealed record UseCaseOutcome<T>
{
    private UseCaseOutcome(UseCaseStatus status, T? value = default, Error? error = null)
    {
        Status = status;
        Value = value;
        Error = error;
    }

    public UseCaseStatus Status { get; }

    /// <summary>The use case's answer; set exactly when <see cref="Status"/> is Succeeded.</summary>
    public T? Value { get; }

    /// <summary>The use case's error; set exactly when <see cref="Status"/> is Failed.</summary>
    public Error? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    public bool IsSuccess => Status == UseCaseStatus.Succeeded;

    internal static UseCaseOutcome<T> From(Result<T> result)
        => result.IsSuccess ? new(UseCaseStatus.Succeeded, result.Value) : new(UseCaseStatus.Failed, error: result.Error);

    internal static UseCaseOutcome<T> SignedOut { get; } = new(UseCaseStatus.SignedOut);

    internal static UseCaseOutcome<T> Forbidden { get; } = new(UseCaseStatus.Forbidden);

    internal static UseCaseOutcome<T> Unavailable { get; } = new(UseCaseStatus.Unavailable);
}
