using Envanex.Web.UseCases;
using Shouldly;

namespace Envanex.IntegrationTests.UseCases;

/// <summary>
/// Several calls of one component, and the answers in every order: only the newest call's answer counts.
/// </summary>
public sealed class LatestCallTests
{
    private readonly List<CancellationToken> _tokens = [];

    // The older answer comes last here. Shown, it would put the previous search's rows under the new one.
    [Fact]
    public async Task RunAsync_WhenTheOlderAnswerComesLast_ShouldDropIt()
    {
        using var latest = new LatestCall();
        var (older, newer) = (new TaskCompletionSource<string>(), new TaskCompletionSource<string>());

        var first = latest.RunAsync(token => Remember(older, token));
        var second = latest.RunAsync(token => Remember(newer, token));

        newer.SetResult("newer");
        (await second).ShouldBe("newer");

        older.SetResult("older");
        (await first).ShouldBeNull();
        latest.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public async Task RunAsync_WhenTheOlderAnswerComesFirst_ShouldDropItAsWell()
    {
        using var latest = new LatestCall();
        var (older, newer) = (new TaskCompletionSource<string>(), new TaskCompletionSource<string>());

        var first = latest.RunAsync(token => Remember(older, token));
        var second = latest.RunAsync(token => Remember(newer, token));

        older.SetResult("older");
        (await first).ShouldBeNull();
        latest.IsRunning.ShouldBeTrue("The newer call is still on its way.");

        newer.SetResult("newer");
        (await second).ShouldBe("newer");
    }

    [Fact]
    public async Task RunAsync_ShouldCancelTheCallBeforeItAndNotItsOwn()
    {
        using var latest = new LatestCall();
        var newer = new TaskCompletionSource<string>();

        var first = latest.RunAsync(ListenAsync);
        var second = latest.RunAsync(token => Remember(newer, token));

        // The first call ended by its cancellation, and its caller has nothing to do and nothing to catch.
        (await first).ShouldBeNull();
        _tokens.Select(token => token.IsCancellationRequested).ShouldBe([true, false]);

        newer.SetResult("newer");
        (await second).ShouldBe("newer");
    }

    [Fact]
    public async Task Dispose_ShouldCancelTheCallOnItsWay()
    {
        var latest = new LatestCall();
        var call = latest.RunAsync(ListenAsync);

        latest.Dispose();

        (await call).ShouldBeNull();
        _tokens.ShouldHaveSingleItem().IsCancellationRequested.ShouldBeTrue();
        latest.IsRunning.ShouldBeFalse();
    }

    // A cancellation that nobody asked for, and any other failure, is the caller's to know.
    [Fact]
    public async Task RunAsync_WhenTheCallFails_ShouldThrowAndBeReadyForTheNext()
    {
        using var latest = new LatestCall();

        await Should.ThrowAsync<InvalidOperationException>(
            () => latest.RunAsync(_ => Task.FromException<string>(new InvalidOperationException())));
        await Should.ThrowAsync<OperationCanceledException>(
            () => latest.RunAsync(_ => Task.FromException<string>(new OperationCanceledException())));

        latest.IsRunning.ShouldBeFalse();
        (await latest.RunAsync(_ => Task.FromResult("next"))).ShouldBe("next");
    }

    private Task<string> Remember(TaskCompletionSource<string> answer, CancellationToken token)
    {
        _tokens.Add(token);

        return answer.Task;
    }

    private async Task<string> ListenAsync(CancellationToken token)
    {
        _tokens.Add(token);
        await Task.Delay(Timeout.Infinite, token);

        return "never";
    }
}
