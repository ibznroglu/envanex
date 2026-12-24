using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication.Models;
using Envanex.Infrastructure.Identity;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// The session host's <see cref="ISessionStateReader"/>: the real reader, behind the per-user
/// behaviour <see cref="SessionReaderControl"/> sets. Test-only; nothing in <c>src/</c> knows it.
/// </summary>
internal sealed class ControllableSessionStateReader : ISessionStateReader
{
    private readonly SessionStateReader _inner;
    private readonly SessionReaderControl _control;

    public ControllableSessionStateReader(SessionStateReader inner, SessionReaderControl control)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(control);

        _inner = inner;
        _control = control;
    }

    public Task<SessionUserState?> ReadAsync(Guid userId, CancellationToken ct)
        => _control.For(userId).ReadAsync(token => _inner.ReadAsync(userId, token), ct);
}
