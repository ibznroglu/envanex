using System.Data.Common;
using System.Security.Claims;
using Envanex.Application.Abstractions.Messaging;
using Envanex.Application.Authentication;
using Envanex.Domain.Common;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Shouldly;

namespace Envanex.IntegrationTests.UseCases;

/// <summary>
/// The one way from a component to a use case: who may go through it, in which dependency scope the use case
/// runs, and how each kind of failure comes back. The policies are the host's own.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class UseCaseInvokerTests : IDisposable
{
    private const int DeniedEventId = 3301;
    private const int DeadlineExceededEventId = 3302;
    private const int DatabaseFaultEventId = 3303;
    private const int BugInAnAbandonedCallEventId = 3304;

    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);

    private readonly UseCase _useCase = new();
    private readonly UserNow _userNow = new();
    private readonly FakeTimeProvider _clock = new();
    private readonly CapturingLoggerProvider _logs = new();
    private readonly LoggerFactory _loggers;
    private readonly ServiceProvider _services;
    private readonly UseCaseInvoker _invoker;

    public UseCaseInvokerTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);

        _services = new ServiceCollection()
            .AddSingleton(_useCase)
            .AddScoped<IQueryHandler<Question, string>, Handler>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _loggers = new LoggerFactory([_logs]);
        _invoker = new UseCaseInvoker(
            _userNow,
            fixture.WebApplicationFactory.Services.GetRequiredService<IAuthorizationService>(),
            _services.GetRequiredService<IServiceScopeFactory>(),
            _clock,
            _loggers.CreateLogger<UseCaseInvoker>());
    }

    public void Dispose()
    {
        _services.Dispose();
        _loggers.Dispose();
        _logs.Dispose();
    }

    [Theory]
    [InlineData(EnvanexRoles.Administrator)]
    [InlineData(EnvanexRoles.Viewer)]
    public async Task ReadAsync_ForAUserWhoMayRead_ShouldReturnTheAnswer(string role)
    {
        _userNow.SignIn(role);

        var outcome = await AskAsync();

        outcome.Status.ShouldBe(UseCaseStatus.Succeeded);
        outcome.Value.ShouldBe(UseCase.Answer);
        outcome.Error.ShouldBeNull();
        _logs.Records.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadAsync_ForAUserWithoutTheRole_ShouldRefuseAndNotRunTheUseCase()
    {
        _userNow.SignIn("Warehouse");

        (await AskAsync()).Status.ShouldBe(UseCaseStatus.Forbidden);

        _useCase.Runs.ShouldBe(0);
        _logs.WithEventId(DeniedEventId).ShouldHaveSingleItem();
    }

    // The heart of it. A circuit is authorized once, when it starts, and lives for hours; a call that trusted
    // that would go on reading after the session has ended.
    [Fact]
    public async Task ReadAsync_ShouldAskWhoTheUserIsOnEveryCall()
    {
        _userNow.SignIn(EnvanexRoles.Viewer);
        (await AskAsync()).IsSuccess.ShouldBeTrue("Control: the user may read before the session ends.");

        _userNow.SignOut();
        (await AskAsync()).Status.ShouldBe(UseCaseStatus.SignedOut);
        _useCase.Runs.ShouldBe(1, "The use case ran for nobody.");

        _userNow.SignIn(EnvanexRoles.Viewer);
        (await AskAsync()).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task ReadAsync_WhenTheUseCaseRefuses_ShouldPassItsErrorOn()
    {
        var error = new Error("Test.Refused", "No.");
        _useCase.Run = _ => Task.FromResult(Result.Failure<string>(error));
        _userNow.SignIn(EnvanexRoles.Viewer);

        var outcome = await AskAsync();

        outcome.Status.ShouldBe(UseCaseStatus.Failed);
        outcome.Error.ShouldBe(error);
        outcome.Value.ShouldBeNull();
        _logs.Records.ShouldBeEmpty();
    }

    // With the circuit's own scope two calls would share one DbContext, which allows one call at a time.
    [Fact]
    public async Task ReadAsync_EachCall_ShouldHaveAScopeOfItsOwnThatEndsWithIt()
    {
        var both = new TaskCompletionSource();
        _useCase.Run = async _ =>
        {
            await both.Task;
            return Result.Success(UseCase.Answer);
        };
        _userNow.SignIn(EnvanexRoles.Viewer);

        var first = AskAsync();
        var second = AskAsync();

        _useCase.Handlers.Count.ShouldBe(2, "Two calls at once shared one handler.");
        _useCase.Handlers.ShouldAllBe(handler => !handler.IsDisposed);

        both.SetResult();
        await Task.WhenAll(first, second).WaitAsync(RealTimeBound);

        _useCase.Handlers.ShouldAllBe(handler => handler.IsDisposed);
    }

    [Fact]
    public async Task ReadAsync_WhenTheCallerCancels_ShouldStopTheUseCaseAndThrow()
    {
        using var caller = new CancellationTokenSource();
        _useCase.Run = ListenAsync;
        _userNow.SignIn(EnvanexRoles.Viewer);

        var call = AskAsync(caller.Token);
        await caller.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => call.WaitAsync(RealTimeBound));
        _useCase.Token.IsCancellationRequested.ShouldBeTrue();
        _logs.Records.ShouldBeEmpty("Leaving a page is not a fault.");
    }

    // A query that its token stops may end as an error of the database, before anyone has seen the token.
    [Fact]
    public async Task ReadAsync_WhenACancelledQueryFailsAsADatabaseFault_ShouldStillCountAsCancelled()
    {
        using var caller = new CancellationTokenSource();
        _useCase.Run = _ =>
        {
            caller.Cancel();

            return Task.FromException<Result<string>>(new DatabaseFault());
        };
        _userNow.SignIn(EnvanexRoles.Viewer);

        await Should.ThrowAsync<OperationCanceledException>(() => AskAsync(caller.Token));
        _logs.Records.ShouldBeEmpty("Leaving a page is not a fault.");
    }

    [Fact]
    public async Task ReadAsync_PastTheDeadline_ShouldGiveUpOnAUseCaseThatDoesNotListen()
    {
        var late = new TaskCompletionSource<Result<string>>();
        _useCase.Run = _ => late.Task;
        _userNow.SignIn(EnvanexRoles.Viewer);

        var call = AskAsync();
        _clock.Advance(UseCaseInvoker.Deadline - TimeSpan.FromMilliseconds(1));
        call.IsCompleted.ShouldBeFalse("Control: the call is waited for until the deadline.");

        _clock.Advance(TimeSpan.FromMilliseconds(1));

        (await call.WaitAsync(RealTimeBound)).Status.ShouldBe(UseCaseStatus.Unavailable);
        _useCase.Token.IsCancellationRequested.ShouldBeTrue("The use case was not told to stop.");
        _logs.WithEventId(DeadlineExceededEventId).ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Error);

        // The scope is the call's, not the caller's: a late query still has its context until it ends.
        var handler = _useCase.Handlers.ShouldHaveSingleItem();
        handler.IsDisposed.ShouldBeFalse();
        late.SetResult(Result.Success(UseCase.Answer));
        await handler.Disposed.WaitAsync(RealTimeBound);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadAsync_WithADatabaseFault_ShouldSayThatItMayPass(bool insideAnotherException)
    {
        // EF Core puts a fault that may pass inside an InvalidOperationException.
        Exception fault = insideAnotherException
            ? new InvalidOperationException("The database is likely to be available again soon.", new DatabaseFault())
            : new DatabaseFault();
        _useCase.Run = _ => Task.FromException<Result<string>>(fault);
        _userNow.SignIn(EnvanexRoles.Viewer);

        (await AskAsync()).Status.ShouldBe(UseCaseStatus.Unavailable);

        _logs.WithEventId(DatabaseFaultEventId).ShouldHaveSingleItem().Exception.ShouldBe(fault);
    }

    // "Try again" is the wrong thing to say about a bug, and an exception that nobody sees stays a bug.
    [Fact]
    public async Task ReadAsync_WithAnyOtherException_ShouldNotHideIt()
    {
        var bug = new InvalidOperationException("A bug.");
        _useCase.Run = _ => Task.FromException<Result<string>>(bug);
        _userNow.SignIn(EnvanexRoles.Viewer);

        (await Should.ThrowAsync<InvalidOperationException>(() => AskAsync())).ShouldBeSameAs(bug);
        _logs.Records.ShouldBeEmpty("The caller has it.");
    }

    // Nobody waits for such a call any more, so without the log nobody would hear of the bug.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadAsync_WhenACallThatWasGivenUpEndsInABug_ShouldLogIt(bool isGivenUpByItsCaller)
    {
        var bug = new InvalidOperationException("A bug.");
        var late = new TaskCompletionSource<Result<string>>();
        using var caller = new CancellationTokenSource();
        _useCase.Run = _ => late.Task;
        _userNow.SignIn(EnvanexRoles.Viewer);
        var call = AskAsync(caller.Token);

        if (isGivenUpByItsCaller)
        {
            await caller.CancelAsync();
            await Should.ThrowAsync<OperationCanceledException>(() => call.WaitAsync(RealTimeBound));
        }
        else
        {
            _clock.Advance(UseCaseInvoker.Deadline);
            (await call.WaitAsync(RealTimeBound)).Status.ShouldBe(UseCaseStatus.Unavailable);
        }

        _logs.WithEventId(BugInAnAbandonedCallEventId).ShouldBeEmpty("Control: the call has not ended yet.");
        late.SetException(bug);

        var record = await _logs.WaitForAsync(BugInAnAbandonedCallEventId);
        record.Level.ShouldBe(LogLevel.Error);
        record.Exception.ShouldBe(bug);
    }

    // The caller hears of its own cancellation, and not of a bug that comes at the same moment.
    [Fact]
    public async Task ReadAsync_WhenABugComesWithTheCallersCancellation_ShouldLogIt()
    {
        var bug = new InvalidOperationException("A bug.");
        using var caller = new CancellationTokenSource();
        _useCase.Run = _ =>
        {
            caller.Cancel();

            return Task.FromException<Result<string>>(bug);
        };
        _userNow.SignIn(EnvanexRoles.Viewer);

        await Should.ThrowAsync<OperationCanceledException>(() => AskAsync(caller.Token));
        _logs.WithEventId(BugInAnAbandonedCallEventId).ShouldHaveSingleItem().Exception.ShouldBe(bug);
    }

    private static async Task<Result<string>> ListenAsync(CancellationToken token)
    {
        await Task.Delay(Timeout.Infinite, token);

        return Result.Success(UseCase.Answer);
    }

    private Task<UseCaseOutcome<string>> AskAsync(CancellationToken cancellationToken = default)
        => _invoker.ReadAsync<Question, string>(new Question(), cancellationToken);

    private sealed record Question;

    /// <summary>What the handler does, and what happened to it.</summary>
    private sealed class UseCase
    {
        public const string Answer = "answer";

        public Func<CancellationToken, Task<Result<string>>> Run { get; set; } = _ => Task.FromResult(Result.Success(Answer));

        public List<Handler> Handlers { get; } = [];

        public int Runs { get; set; }

        public CancellationToken Token { get; set; }
    }

    private sealed class Handler : IQueryHandler<Question, string>, IDisposable
    {
        private readonly UseCase _useCase;
        private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Handler(UseCase useCase)
        {
            _useCase = useCase;
            _useCase.Handlers.Add(this);
        }

        public bool IsDisposed => _disposed.Task.IsCompleted;

        public Task Disposed => _disposed.Task;

        public Task<Result<string>> HandleAsync(Question query, CancellationToken ct = default)
        {
            _useCase.Runs++;
            _useCase.Token = ct;

            return _useCase.Run(ct);
        }

        public void Dispose() => _disposed.TrySetResult();
    }

    /// <summary>The circuit's provider, as far as the invoker sees it: a state that can change at any time.</summary>
    private sealed class UserNow : AuthenticationStateProvider
    {
        private ClaimsPrincipal _user = new(new ClaimsIdentity());

        public void SignIn(string role) => _user = new(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "Test"));

        public void SignOut() => _user = new(new ClaimsIdentity());

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(_user));
    }

    private sealed class DatabaseFault : DbException;
}
