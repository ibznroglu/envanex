using System.Security.Claims;
using Envanex.Application.Authentication;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Envanex.IntegrationTests.Sessions;

/// <summary>
/// The provider's one write point on the shared session host: how state sets and verdicts order
/// under its lock, and how their notifications are delivered.
/// </summary>
/// <remarks>
/// An ordering claim rests on observed facts, never on elapsed time. The lock comes from
/// <see cref="ProviderLockProbe.FindLock"/>; the host's clock records the reads made under it, with
/// their threads; a writer that must wait runs on a dedicated thread and is observed blocked while the
/// lock is known to be held; subscribers record what they see and the test thread asserts it. Every
/// case releases what it blocks before its scope is disposed, because <c>Dispose</c> takes the lock,
/// and awaits every run a set started after that disposal. "The sign-out setup": an overdue principal
/// is set, its read hangs, the user is deleted, and the read is released, so the run applies anonymous
/// in its own continuation. Delivery cases that need no run use completed, unauthenticated states,
/// told apart by a claim.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class CircuitStateWriteTests : IAsyncLifetime
{
    private const string Password = "Envanex-Session-Parola-1";
    private const string EmailPrefix = "circuit-write-";
    private const string EmailDomain = "@envanex.test";
    private const string StateClaimType = "circuit-test-state";

    private const int StateFailedEventId = 3201;

    private static readonly TimeSpan RealTimeBound = TimeSpan.FromSeconds(10);

    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public CircuitStateWriteTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private TimeSpan Interval => _host.Options.RevalidationInterval;

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Provider_WhenAnInvalidVerdictIsApplied_ShouldStartNoRunAndALaterStateSetShouldStartOne()
    {
        var email = Email("invalid-verdict");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = await CreatePrincipalAsync(email, now - Interval, now - Interval);

        // Validated now, so its run waits for its due time; built before the setup deletes the user.
        var fresh = StateOf(await CreatePrincipalAsync(email, now, now));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();
        Task? recordedDuringDelivery = null;

        try
        {
            _host.TimeProvider.RecordReadsUnder(circuit.Lock);

            var (runA, setterThread) = await BeginSignOutSetupAsync(circuit, email, overdue, reads);
            await reads.ReleaseAsync();
            await runA.WaitAsync(RealTimeBound);

            var setupReads = _host.TimeProvider.RecordedReads;
            setupReads.Count.ShouldBe(2, "The setup's in-lock reads are not [the set's, the verdict's].");
            setupReads[0].ManagedThreadId.ShouldBe(setterThread);

            // B11's second way: run A, the only other writer, has completed.
            var afterTheSignOut = circuit.Provider.CurrentRun;
            afterTheSignOut.IsCompleted.ShouldBeTrue("The run's sign-out write did not store a completed task.");
            afterTheSignOut.ShouldNotBeSameAs(runA);
            IsAnonymous(circuit.State).ShouldBeTrue("Control: the setup must sign the circuit out.");
            reads.CallCount.ShouldBe(1);

            circuit.Provider.AuthenticationStateChanged += state =>
            {
                if (ReferenceEquals(state, fresh))
                {
                    Volatile.Write(ref recordedDuringDelivery, circuit.Provider.CurrentRun);
                }
            };

            var laterSetThread = Environment.CurrentManagedThreadId;
            var runB = circuit.Set(fresh);

            var allReads = _host.TimeProvider.RecordedReads;
            allReads.Count.ShouldBe(3, "The later set did not add exactly one in-lock read.");
            allReads[2].ManagedThreadId.ShouldBe(laterSetThread);

            Volatile.Read(ref recordedDuringDelivery).ShouldBeSameAs(runB, "The later set delivered before it stored its run's task.");
            runB.IsCompleted.ShouldBeFalse("The later set started no run.");
            reads.CallCount.ShouldBe(1, "The later set's run read the store before its due time.");
            circuit.State.ShouldBeSameAs(fresh);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenASubscriberSetsAStateFromInsideANotification_ShouldNotDeadlockAndShouldDeliverItAfterwards()
    {
        var email = Email("nested-set");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var fresh = StateOf(await CreatePrincipalAsync(email, now, now));
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();
        var deliveries = new Recorder();
        Task? nestedRun = null;
        var countAfterTheNestedSet = -1;
        var subscriberThread = 0;

        try
        {
            _host.TimeProvider.RecordReadsUnder(circuit.Lock);

            var (runA, setterThread) = await BeginSignOutSetupAsync(circuit, email, overdue, reads);

            circuit.Provider.AuthenticationStateChanged += state =>
            {
                deliveries.Record(state, circuit.Lock);

                if (IsAnonymous(state) && Volatile.Read(ref nestedRun) is null)
                {
                    circuit.Provider.SetAuthenticationState(fresh);

                    // B11's first way: run A's sign-out write stored before it delivered.
                    var run = circuit.Provider.CurrentRun;
                    circuit.Capture(run);

                    Volatile.Write(ref countAfterTheNestedSet, deliveries.Count);
                    Volatile.Write(ref subscriberThread, Environment.CurrentManagedThreadId);
                    Volatile.Write(ref nestedRun, run);
                }
            };

            await reads.ReleaseAsync();
            await runA.WaitAsync(RealTimeBound);

            var records = deliveries.Records;
            records.Select(record => NameOf(record.State)).ShouldBe(["anonymous", "authenticated"]);
            records[1].State.ShouldBeSameAs(fresh);
            records[0].LockHeld.ShouldBeFalse("The subscriber was called under the provider's lock.");
            Volatile.Read(ref countAfterTheNestedSet).ShouldBe(1, "The nested set raised its state before it returned.");

            var inLockReads = _host.TimeProvider.RecordedReads;
            inLockReads.Count.ShouldBe(3, "The in-lock reads are not [the set's, the verdict's, the nested set's].");
            inLockReads[0].ManagedThreadId.ShouldBe(setterThread);
            inLockReads[1].ManagedThreadId.ShouldBe(Volatile.Read(ref subscriberThread), "The verdict was not applied on the delivering thread.");
            inLockReads[2].ManagedThreadId.ShouldBe(Volatile.Read(ref subscriberThread), "The nested set's read was not made on the subscriber's thread.");

            var recorded = Volatile.Read(ref nestedRun).ShouldNotBeNull();
            recorded.IsCompleted.ShouldBeFalse("The nested set started no run.");
            reads.CallCount.ShouldBe(1, "The nested set's run read the store before its due time.");

            // After run A: its store came before its delivery, and nothing stored after the nested set.
            circuit.Provider.CurrentRun.ShouldBeSameAs(recorded);
            circuit.State.ShouldBeSameAs(fresh);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    [Fact]
    public async Task Provider_WhenAStateIsSetWhileAVerdictIsBeingApplied_ShouldWaitForTheLockAndKeepTheNewerState()
    {
        var email = Email("external-writer");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();
        var deliveries = new Recorder();

        // Unauthenticated, so it starts no run: its set may overlap run A's after-lock store, where
        // CurrentRun could not capture a run.
        var newer = NamedState("newer");
        TestThread? writer = null;

        try
        {
            var (runA, _) = await BeginSignOutSetupAsync(circuit, email, overdue, reads);
            circuit.Provider.AuthenticationStateChanged += state => deliveries.Record(state, circuit.Lock);

            _host.TimeProvider.RecordReadsUnder(circuit.Lock);
            var verdictsRead = _host.TimeProvider.BlockNextReadUnder(circuit.Lock);

            await reads.ReleaseAsync();

            // B4's clock read is blocked on a thread that holds the lock.
            await verdictsRead.Entered.WaitAsync(RealTimeBound);

            writer = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(newer));
            await ProviderLockProbe.WaitUntilBlockedAsync(writer.Thread, RealTimeBound);

            verdictsRead.Release();

            (await CompletionOf(writer)).ShouldBeNull("The writer's set threw.");
            await runA.WaitAsync(RealTimeBound);

            var inLockReads = _host.TimeProvider.RecordedReads;
            inLockReads.Count.ShouldBe(2, "The in-lock reads are not [the verdict's, the writer's].");
            inLockReads[0].ManagedThreadId.ShouldBe(verdictsRead.ReadingThreadId);
            inLockReads[1].ManagedThreadId.ShouldBe(writer.Thread.ManagedThreadId);

            circuit.State.ShouldBeSameAs(newer, "The verdict applied after the newer set overwrote it.");

            var names = deliveries.Records.Select(record => NameOf(record.State)).ToList();
            names.ShouldNotBeEmpty();
            names[^1].ShouldBe("newer", "A notification followed the newer state's.");
            names.Take(names.Count - 1).ShouldAllBe(name => name == "anonymous");
            names.Count.ShouldBeLessThanOrEqualTo(2);
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();

            if (writer is not null)
            {
                await CompletionOf(writer);
            }
        }
    }

    [Fact]
    public Task Provider_WhenAStateIsSetWhileANotificationIsBeingDelivered_ShouldDeliverTheNewerStateAfterIt()
        => SetDuringABlockedDeliveryAsync(["newer"]);

    [Fact]
    public Task Provider_WhenTwoStatesAreSetDuringOneDelivery_ShouldDeliverOnlyTheNewest()
        => SetDuringABlockedDeliveryAsync(["middle", "newest"]);

    [Fact]
    public async Task Provider_WhenAStateIsSetAtTheEndOfADelivery_ShouldStillDeliverIt()
    {
        var circuit = OpenCircuit();
        var deliveries = new Recorder();
        var first = NamedState("S1");
        var second = NamedState("S2");
        var third = NamedState("S3");
        var subscriberEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var subscriberExited = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var holderEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSubscriber = new Gate();
        var go = new Gate();
        var countAfterTheSecondSet = -1;
        TestThread? deliverer = null;
        TestThread? holder = null;
        TestThread? thirdWriter = null;

        circuit.Provider.AuthenticationStateChanged += state =>
        {
            deliveries.Record(state, circuit.Lock);

            if (ReferenceEquals(state, first))
            {
                subscriberEntered.TrySetResult();
                releaseSubscriber.Wait();

                // The last act: from here the deliverer goes to its check-and-release section.
                subscriberExited.TrySetResult();
            }
        };

        try
        {
            _host.TimeProvider.RecordReadsUnder(circuit.Lock);

            deliverer = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(first));
            await subscriberEntered.Task.WaitAsync(RealTimeBound);

            holder = ProviderLockProbe.StartThread(() =>
            {
                circuit.Lock.Enter();

                try
                {
                    holderEntered.TrySetResult();
                    go.WaitOrThrow("The holder was not signalled within the bound.");

                    // Re-enters the lock.
                    circuit.Provider.SetAuthenticationState(second);
                    Volatile.Write(ref countAfterTheSecondSet, deliveries.Count);
                }
                finally
                {
                    circuit.Lock.Exit();
                }
            });

            await holderEntered.Task.WaitAsync(RealTimeBound);

            releaseSubscriber.Open();
            await subscriberExited.Task.WaitAsync(RealTimeBound);

            // The deliverer has left the subscriber and waits at the lock the holder holds.
            await ProviderLockProbe.WaitUntilBlockedAsync(deliverer.Thread, RealTimeBound);

            go.Open();

            (await CompletionOf(holder)).ShouldBeNull("The holder's set threw.");
            (await CompletionOf(deliverer)).ShouldBeNull("The deliverer's set threw.");

            Volatile.Read(ref countAfterTheSecondSet).ShouldBe(1, "S2's set raised its state while a delivery was in progress.");

            var records = deliveries.Records;
            records.Select(record => NameOf(record.State)).ShouldBe(["S1", "S2"]);
            records[1].ThreadId.ShouldBe(deliverer.Thread.ManagedThreadId, "S2 was not raised by the deliverer.");

            var inLockReads = _host.TimeProvider.RecordedReads;
            inLockReads.Count.ShouldBe(2);
            inLockReads[0].ManagedThreadId.ShouldBe(deliverer.Thread.ManagedThreadId);
            inLockReads[1].ManagedThreadId.ShouldBe(holder.Thread.ManagedThreadId);

            // The role was released: a later set from another thread delivers itself.
            thirdWriter = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(third));
            (await CompletionOf(thirdWriter)).ShouldBeNull("The third set threw.");

            records = deliveries.Records;
            records.Select(record => NameOf(record.State)).ShouldBe(["S1", "S2", "S3"]);
            records[2].ThreadId.ShouldBe(thirdWriter.Thread.ManagedThreadId, "S3 was not raised by its own thread.");
            circuit.State.ShouldBeSameAs(third);
            NoUnexpectedStateFailures();
        }
        finally
        {
            releaseSubscriber.Open();
            go.Open();
            _host.TimeProvider.Disarm();
            await circuit.EndAsync();
            await CompletionsOf(deliverer, holder, thirdWriter);
        }
    }

    [Theory]
    [InlineData("Once")]
    [InlineData("EveryRaise")]
    public async Task Provider_WhenASubscriberThrowsDuringADelivery_ShouldStillDeliverTheNewerStateAndRethrowAfterwards(string throws)
    {
        var circuit = OpenCircuit();
        var deliveries = new Recorder();
        var first = NamedState("S1");
        var second = NamedState("S2");
        var third = NamedState("S3");
        var failureOnFirst = new InvalidOperationException("The subscriber failed on S1.");
        var failureOnSecond = new InvalidOperationException("The subscriber failed on S2.");
        var everyRaise = throws == "EveryRaise";
        var throwing = 1;
        var countWhenTheSecondSetReturned = -1;
        TestThread? firstWriter = null;
        TestThread? secondWriter = null;
        TestThread? thirdWriter = null;

        circuit.Provider.AuthenticationStateChanged += state =>
        {
            deliveries.Record(state, circuit.Lock);

            if (Volatile.Read(ref throwing) == 0)
            {
                return;
            }

            if (ReferenceEquals(state, first))
            {
                var writer = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(second));
                Volatile.Write(ref secondWriter, writer);
                WaitFor(writer);
                Volatile.Write(ref countWhenTheSecondSetReturned, deliveries.Count);

                throw failureOnFirst;
            }

            if (ReferenceEquals(state, second) && everyRaise)
            {
                throw failureOnSecond;
            }
        };

        try
        {
            firstWriter = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(first));

            var thrown = (await CompletionOf(firstWriter)).ShouldNotBeNull("The S1 set did not rethrow the subscriber's exception.");

            if (everyRaise)
            {
                thrown.ShouldBeOfType<AggregateException>().InnerExceptions.ShouldBe([failureOnFirst, failureOnSecond]);
            }
            else
            {
                thrown.ShouldBeSameAs(failureOnFirst);
            }

            var secondThread = Volatile.Read(ref secondWriter).ShouldNotBeNull();
            (await CompletionOf(secondThread)).ShouldBeNull("The S2 set threw.");
            Volatile.Read(ref countWhenTheSecondSetReturned).ShouldBe(1, "The S2 set raised its state while a delivery was in progress.");

            var records = deliveries.Records;
            records.Select(record => NameOf(record.State)).ShouldBe(["S1", "S2"]);
            records[1].ThreadId.ShouldBe(firstWriter.Thread.ManagedThreadId, "S2 was not raised by the deliverer.");
            circuit.State.ShouldBeSameAs(second);

            // The role was released: a later set from another thread delivers itself.
            Volatile.Write(ref throwing, 0);
            thirdWriter = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(third));
            (await CompletionOf(thirdWriter)).ShouldBeNull("The S3 set threw.");

            records = deliveries.Records;
            records.Select(record => NameOf(record.State)).ShouldBe(["S1", "S2", "S3"]);
            records[2].ThreadId.ShouldBe(thirdWriter.Thread.ManagedThreadId, "S3 was not raised by its own thread.");
            NoUnexpectedStateFailures();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await circuit.EndAsync();
            await CompletionsOf(firstWriter, Volatile.Read(ref secondWriter), thirdWriter);
        }
    }

    [Fact]
    public async Task Provider_WhenASubscriberThrowsDuringTheRunsOwnDelivery_ShouldLogTheErrorAndEndTheRun()
    {
        var email = Email("subscriber-throws");
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();
        var deliveries = new Recorder();
        var failure = new InvalidOperationException("The subscriber failed on the sign-out.");

        try
        {
            var (runA, _) = await BeginSignOutSetupAsync(circuit, email, overdue, reads);

            circuit.Provider.AuthenticationStateChanged += state =>
            {
                deliveries.Record(state, circuit.Lock);

                if (IsAnonymous(state))
                {
                    throw failure;
                }
            };

            await reads.ReleaseAsync();
            await runA.WaitAsync(RealTimeBound);

            runA.Status.ShouldBe(TaskStatus.RanToCompletion, "The run faulted.");
            NameOf(deliveries.Records.ShouldHaveSingleItem().State).ShouldBe("anonymous");

            var record = _host.Logs.WithEventId(StateFailedEventId).ShouldHaveSingleItem();
            record.Level.ShouldBe(LogLevel.Error);
            record.Exception.ShouldBeSameAs(failure);
            record.Message.ShouldContain("SubscriberThrew");
            record.Message.ShouldContain(userId.ToString(), Case.Insensitive);

            IsAnonymous(circuit.State).ShouldBeTrue();
        }
        finally
        {
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
        }
    }

    private static string Email(string name) => EmailPrefix + name + EmailDomain;

    private static Task<AuthenticationState> StateOf(ClaimsPrincipal principal)
        => Task.FromResult(new AuthenticationState(principal));

    /// <summary>A completed, unauthenticated state, told apart by a claim.</summary>
    private static Task<AuthenticationState> NamedState(string name)
        => StateOf(new ClaimsPrincipal(new ClaimsIdentity([new Claim(StateClaimType, name)])));

    /// <summary>
    /// A named state's claim; otherwise <c>authenticated</c> or <c>anonymous</c>.
    /// </summary>
    private static string NameOf(Task<AuthenticationState> state)
    {
        if (!state.IsCompletedSuccessfully)
        {
            return "not completed";
        }

        var user = state.Result.User;

        return user.FindFirst(StateClaimType)?.Value
            ?? (user.Identity?.IsAuthenticated == true ? "authenticated" : "anonymous");
    }

    private static bool IsAnonymous(Task<AuthenticationState> state) => NameOf(state) == "anonymous";

    /// <summary>
    /// Awaits a test thread within the real-time bound, and returns what its action threw, or
    /// <see langword="null"/>.
    /// </summary>
    private static async Task<Exception?> CompletionOf(TestThread thread)
    {
        await Task.WhenAny(thread.Completion, Task.Delay(RealTimeBound));

        thread.Completion.IsCompleted.ShouldBeTrue($"Thread {thread.Thread.ManagedThreadId} did not finish within the bound.");

        return thread.Completion.Exception?.InnerExceptions.Single();
    }

    /// <summary>Awaits, in <c>finally</c>, every thread a case started, whatever it ended with.</summary>
    private static async Task CompletionsOf(params TestThread?[] threads)
    {
        foreach (var thread in threads)
        {
            if (thread is not null)
            {
                await Task.WhenAny(thread.Completion, Task.Delay(RealTimeBound));
            }
        }
    }

    /// <summary>Blocks a subscriber until <paramref name="thread"/> ends, within the real-time bound.</summary>
    private static void WaitFor(TestThread thread)
        => _ = ((IAsyncResult)thread.Completion).AsyncWaitHandle.WaitOne(RealTimeBound);

    /// <summary>
    /// The notification-order cases: the sign-out setup, with a subscriber attached after the first set
    /// that records at exit and blocks on its first notification, the run's anonymous. Each of
    /// <paramref name="names"/> is then set on a dedicated thread, in order, during that delivery; only
    /// the last may be raised after it.
    /// </summary>
    private async Task SetDuringABlockedDeliveryAsync(string[] names)
    {
        var email = Email("blocked-delivery-" + names.Length);
        var userId = await RecreateUserAsync(email);
        var now = _host.Clock.GetUtcNow();
        var overdue = await CreatePrincipalAsync(email, now - Interval, now - Interval);
        var reads = _host.Reader.For(userId);
        var circuit = OpenCircuit();
        var deliveries = new Recorder();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSubscriber = new Gate();
        var callsEntered = 0;
        var deliveringThread = 0;
        var writers = new List<TestThread>();

        try
        {
            var (runA, _) = await BeginSignOutSetupAsync(circuit, email, overdue, reads);

            circuit.Provider.AuthenticationStateChanged += state =>
            {
                if (Interlocked.Increment(ref callsEntered) == 1)
                {
                    Volatile.Write(ref deliveringThread, Environment.CurrentManagedThreadId);
                    entered.TrySetResult();
                    releaseSubscriber.Wait();
                }

                // At exit, so that a raise made during the blocked one would be recorded first.
                deliveries.Record(state, circuit.Lock);
            };

            _host.TimeProvider.RecordReadsUnder(circuit.Lock);

            await reads.ReleaseAsync();
            await entered.Task.WaitAsync(RealTimeBound);

            foreach (var name in names)
            {
                var state = NamedState(name);
                var writer = ProviderLockProbe.StartThread(() => circuit.Provider.SetAuthenticationState(state));
                writers.Add(writer);

                (await CompletionOf(writer)).ShouldBeNull($"The {name} set threw.");
                Volatile.Read(ref callsEntered).ShouldBe(1, $"The {name} set raised its state while a delivery was in progress.");
            }

            deliveries.Records.ShouldBeEmpty("Control: the subscriber must still be blocked in its first notification.");

            var inLockReads = _host.TimeProvider.RecordedReads;
            inLockReads.Count.ShouldBe(names.Length + 1, "The in-lock reads are not the verdict's and one per set.");
            inLockReads[0].ManagedThreadId.ShouldBe(Volatile.Read(ref deliveringThread), "The verdict was not applied on the delivering thread.");

            for (var index = 0; index < writers.Count; index++)
            {
                inLockReads[index + 1].ManagedThreadId.ShouldBe(writers[index].Thread.ManagedThreadId);
            }

            releaseSubscriber.Open();
            await runA.WaitAsync(RealTimeBound);

            var records = deliveries.Records;
            records.Select(record => NameOf(record.State)).ShouldBe(["anonymous", names[^1]]);
            records.ShouldAllBe(record => record.ThreadId == deliveringThread);
            NameOf(circuit.State).ShouldBe(names[^1]);
            NoUnexpectedStateFailures();
        }
        finally
        {
            releaseSubscriber.Open();
            _host.TimeProvider.Disarm();
            await reads.ReleaseAsync();
            await circuit.EndAsync();
            await CompletionsOf([.. writers]);
        }
    }

    /// <summary>
    /// The sign-out setup up to the release: an overdue principal is set on the calling thread, its read
    /// hangs, and the user is deleted. The caller releases the read; the run then applies anonymous in
    /// its own continuation.
    /// </summary>
    /// <returns>Run A's task, captured right after the set, and the thread that made the set.</returns>
    private async Task<(Task RunA, int SetterThread)> BeginSignOutSetupAsync(
        Circuit circuit, string email, ClaimsPrincipal overdue, UserReadControl reads)
    {
        reads.Hang(observeToken: false);

        var setterThread = Environment.CurrentManagedThreadId;
        var runA = circuit.Set(StateOf(overdue));

        await reads.WaitForCallAsync(1);
        await DeleteUserAsync(email);

        return (runA, setterThread);
    }

    private Circuit OpenCircuit() => new(_host.Factory.Services);

    private Task<ClaimsPrincipal> CreatePrincipalAsync(string email, DateTimeOffset startedAt, DateTimeOffset validatedAt)
        => SessionPrincipalFactory.CreateAsync(_host.Factory.Services, email, startedAt, validatedAt);

    private void NoUnexpectedStateFailures()
        => _host.Logs.WithEventId(StateFailedEventId).ShouldBeEmpty("The provider logged an Error 3201 this case does not expect.");

    private async Task DeleteUserAsync(string email)
    {
        using var scope = _host.Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var user = (await userManager.FindByEmailAsync(email)).ShouldNotBeNull();

        (await userManager.DeleteAsync(user)).Succeeded.ShouldBeTrue();
    }

    /// <summary>
    /// A fresh user of this class, in <see cref="EnvanexRoles.Viewer"/>: any user left at the email is
    /// deleted first, so no state from an earlier run of the case survives.
    /// </summary>
    private async Task<Guid> RecreateUserAsync(string email)
    {
        var services = _host.Factory.Services;

        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);

        using (var scope = services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

            if (await userManager.FindByEmailAsync(email) is { } existing)
            {
                (await userManager.DeleteAsync(existing)).Succeeded.ShouldBeTrue();
            }
        }

        var userId = await IdentitySeeder.CreateUserAsync(services, email, Password);
        await IdentitySeeder.EnsureUserInRoleAsync(services, email, EnvanexRoles.Viewer);

        return userId;
    }

    /// <summary>A notification a subscriber received, with what it saw when it received it.</summary>
    private sealed record Delivery(Task<AuthenticationState> State, bool LockHeld, int ThreadId);

    /// <summary>What a subscriber records, for the test thread to assert.</summary>
    private sealed class Recorder
    {
        private readonly Lock _gate = new();
        private readonly List<Delivery> _deliveries = [];

        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _deliveries.Count;
                }
            }
        }

        public IReadOnlyList<Delivery> Records
        {
            get
            {
                lock (_gate)
                {
                    return [.. _deliveries];
                }
            }
        }

        public void Record(Task<AuthenticationState> state, Lock providerLock)
        {
            var delivery = new Delivery(state, providerLock.IsHeldByCurrentThread, Environment.CurrentManagedThreadId);

            lock (_gate)
            {
                _deliveries.Add(delivery);
            }
        }
    }

    /// <summary>A one-shot signal a dedicated thread or a subscriber waits on with the real-time bound.</summary>
    private sealed class Gate
    {
        private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Open() => _opened.TrySetResult();

        /// <summary>For a subscriber, which records rather than throws: false when the bound passed.</summary>
        public bool Wait() => ((IAsyncResult)_opened.Task).AsyncWaitHandle.WaitOne(RealTimeBound);

        public void WaitOrThrow(string message)
        {
            if (!Wait())
            {
                throw new TimeoutException(message);
            }
        }
    }

    /// <summary>A provider from a scope of its own, and the runs its sets started.</summary>
    private sealed class Circuit
    {
        private readonly IServiceScope _scope;
        private readonly Lock _gate = new();
        private readonly List<Task> _runs = [];

        public Circuit(IServiceProvider services)
        {
            _scope = services.CreateScope();
            Provider = _scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()
                .ShouldBeOfType<RevalidatingIdentityAuthenticationStateProvider>();
            Lock = ProviderLockProbe.FindLock(Provider);
        }

        public RevalidatingIdentityAuthenticationStateProvider Provider { get; }

        public Lock Lock { get; }

        public Task<AuthenticationState> State => Provider.GetAuthenticationStateAsync();

        /// <summary>
        /// Sets <paramref name="state"/> and captures <c>CurrentRun</c> right after the set, on the
        /// thread that made it (the run-await rule).
        /// </summary>
        public Task Set(Task<AuthenticationState> state)
        {
            Provider.SetAuthenticationState(state);

            var run = Provider.CurrentRun;
            Capture(run);

            return run;
        }

        public void Capture(Task run)
        {
            lock (_gate)
            {
                _runs.Add(run);
            }
        }

        /// <summary>
        /// The run-await rule: disposes the scope, then awaits every captured run within the bound.
        /// </summary>
        public async Task EndAsync()
        {
            _scope.Dispose();

            Task[] runs;

            lock (_gate)
            {
                runs = [.. _runs];
            }

            await Task.WhenAll(runs).WaitAsync(RealTimeBound);
        }
    }
}
