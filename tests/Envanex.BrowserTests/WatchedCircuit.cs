using System.Collections.Concurrent;
using System.Security.Claims;
using Envanex.Web.UseCases;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Envanex.BrowserTests;

/// <summary>The circuits of one site, in the order in which they were opened.</summary>
internal sealed class CircuitLog
{
    private readonly ConcurrentQueue<WatchedCircuit> _circuits = new();

    /// <summary>The circuits that were opened for this user.</summary>
    public IReadOnlyList<WatchedCircuit> Of(string email) => [.. _circuits.Where(circuit => circuit.Email == email)];

    public void Add(WatchedCircuit circuit) => _circuits.Enqueue(circuit);
}

/// <summary>
/// Stands in a circuit's own dependency scope and writes down who the circuit's user was, and when. What it
/// holds is what the circuit's components hold, so a test can call from inside a live circuit.
/// </summary>
internal sealed class WatchedCircuit : CircuitHandler
{
    private readonly ConcurrentQueue<StateSet> _states = new();
    private readonly CircuitLog _log;
    private int _connections;
    private volatile bool _isGone;

    // The framework makes the handlers when the circuit gets its first components. By then the hub has set the
    // user: the provider has no state to give before that, and says so by throwing.
    public WatchedCircuit(CircuitLog log, AuthenticationStateProvider provider, UseCaseInvoker invoker)
    {
        _log = log;
        Provider = provider;
        Invoker = invoker;
        Remember(provider.GetAuthenticationStateAsync().GetAwaiter().GetResult());
        provider.AuthenticationStateChanged += async state => Remember(await state);
    }

    public AuthenticationStateProvider Provider { get; }

    public UseCaseInvoker Invoker { get; }

    /// <summary>The state that the circuit started with, and every one that was set after it.</summary>
    public IReadOnlyList<StateSet> States => [.. _states];

    /// <summary>How often a browser has connected to it: once at the start, and once for every reconnect.</summary>
    public int Connections => Volatile.Read(ref _connections);

    /// <summary>Whether it has ended. A circuit that is paused ends once its state is kept.</summary>
    public bool IsGone => _isGone;

    public string? Email => _states.TryPeek(out var first) ? first.User.FindFirst(ClaimTypes.Email)?.Value : null;

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _log.Add(this);

        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _connections);

        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _isGone = true;

        return Task.CompletedTask;
    }

    private void Remember(AuthenticationState state) => _states.Enqueue(new StateSet(DateTimeOffset.UtcNow, state.User));
}

/// <summary>One write of a circuit's authentication state.</summary>
internal sealed record StateSet(DateTimeOffset At, ClaimsPrincipal User)
{
    public bool IsSignedIn => User.Identity?.IsAuthenticated == true;
}
