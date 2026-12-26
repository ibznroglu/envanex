using System.Security.Claims;
using System.Text.RegularExpressions;
using Envanex.Application.Authentication;
using Envanex.Application.Products.DTOs;
using Envanex.Application.Products.Queries;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Envanex.Web.UseCases;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Shouldly;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// The end of a session, seen in an open page. The provider's own tests prove the rules on a clock that they
/// turn by hand (<c>CircuitSessionRevalidationTests</c>); here a real browser holds a real circuit, and the
/// hub, the connection and the page have to do their part.
/// </summary>
/// <remarks>
/// The site has short times of its own. When a circuit's user went is read from the server, so a slow machine
/// makes a test slower and not wrong, and the next check is due an interval after the last one, which the
/// principal carries. That the page followed is asked of the page.
/// </remarks>
[Collection(BrowserCollection.Name)]
public sealed class LiveCircuitTests : IAsyncLifetime
{
    private const string DemoEmail = "browser-demo@envanex.test";

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(2);

    private readonly BrowserFixture _fixture;
    private Site _site = null!;

    public LiveCircuitTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        _site = _fixture.StartSite(new Dictionary<string, string?>
        {
            ["Auth:Session:RevalidationInterval"] = Interval.ToString("c"),
            ["Auth:Session:ValidationDeadline"] = Deadline.ToString("c"),
            ["Demo:Enabled"] = "true",
            ["Demo:Email"] = DemoEmail,
            ["Demo:Password"] = BrowserFixture.Password,
        });

        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    [Theory]
    [InlineData("StampChange")]
    [InlineData("RoleRemoval")]
    [InlineData("RoleAddition")]
    [InlineData("Deletion")]
    [InlineData("DemoDisable")]
    public async Task LiveCircuit_AfterARevocation_ShouldTurnAnonymousWithinIntervalPlusDeadline(string revocation)
    {
        ArgumentNullException.ThrowIfNull(revocation);

        var email = revocation == "DemoDisable" ? DemoEmail : await CreateReaderAsync(revocation);
        await using var visit = await SignInAsync(email);
        var circuit = _site.Circuits.Of(email).ShouldHaveSingleItem();

        var revokedAt = await RevokeAsync(email, revocation);

        await ShouldTurnAnonymousInTimeAsync(circuit, revokedAt);
        await ShouldShowThatTheSessionHasEndedAsync(visit.Page);
        await Axe.ShouldFindNothingAsync(visit.Page);
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task Invoker_AfterTheCircuitTurnsAnonymous_ShouldDenyTheNextCall()
    {
        var email = await CreateReaderAsync("invoker");
        await using var visit = await SignInAsync(email);
        var circuit = _site.Circuits.Of(email).ShouldHaveSingleItem();

        // The circuit's own invoker, as its components have it.
        (await ReadAsync()).IsSuccess.ShouldBeTrue("Control: the user may read while the session lives.");

        var revokedAt = await RevokeAsync(email, "StampChange");
        await ShouldTurnAnonymousInTimeAsync(circuit, revokedAt);
        var questions = _site.Database.Questions;

        (await ReadAsync()).Status.ShouldBe(UseCaseStatus.SignedOut);
        _site.Database.Questions.ShouldBe(questions, "The refused call reached the database.");

        Task<UseCaseOutcome<ProductPageDto>> ReadAsync()
            => circuit.Invoker.ReadAsync<GetProductListQuery, ProductPageDto>(new GetProductListQuery { Skip = 0, Take = 1 }, CancellationToken.None);
    }

    // The bound counts from the session's last check. A new circuit or a new connection starts no new count, or
    // a page that is reloaded often enough would never be checked.
    [Fact]
    public async Task LiveCircuit_AfterAReloadOrANewTab_ShouldStillTurnAnonymousWithinTheBound()
    {
        var email = await CreateReaderAsync("reload");
        await using var visit = await SignInAsync(email);
        await PassMostOfTheIntervalAsync(_site.Circuits.Of(email).ShouldHaveSingleItem());

        await visit.Page.ReloadAsync();
        await visit.WaitForTheCircuitAsync();
        var tab = await visit.OpenTabAsync("/?page=2");
        await Visit.WaitForTheCircuitAsync(tab);
        var circuits = _site.Circuits.Of(email);
        circuits.Count.ShouldBe(3, "Control: the reload and the tab have a circuit each.");

        var revokedAt = await RevokeAsync(email, "StampChange");

        foreach (var (circuit, page) in new[] { (circuits[1], visit.Page), (circuits[2], tab) })
        {
            await ShouldTurnAnonymousInTimeAsync(circuit, revokedAt);
            await ShouldShowThatTheSessionHasEndedAsync(page);
        }
    }

    [Fact]
    public async Task LiveCircuit_AfterADroppedTransport_ShouldStillTurnAnonymousWithinTheBound()
    {
        var email = await CreateReaderAsync("dropped");
        await using var line = Line.To(_site.Address);
        await using var visit = await SignInAsync(email, line.Address);
        var circuit = _site.Circuits.Of(email).ShouldHaveSingleItem();
        await PassMostOfTheIntervalAsync(circuit);

        await DropAsync(connections: 2);
        var revokedAt = await RevokeAsync(email, "StampChange");

        await ShouldTurnAnonymousInTimeAsync(circuit, revokedAt);
        await ShouldShowThatTheSessionHasEndedAsync(visit.Page);

        // A signed-out page that loses its connection comes back to the same circuit, and stays signed out.
        await DropAsync(connections: 3);
        circuit.States[^1].IsSignedIn.ShouldBeFalse();
        await ShouldShowThatTheSessionHasEndedAsync(visit.Page);
        _site.Circuits.Of(email).ShouldHaveSingleItem();

        async Task DropAsync(int connections)
        {
            line.Drop();
            await Eventually.ShouldBeTrueAsync(() => circuit.Connections == connections, "The page did not come back to its circuit.");
        }
    }

    // Somebody signs in with another account, in another tab of the same browser. The open page's next connection
    // brings that account, and it may not see what the first one was shown.
    [Fact]
    public async Task LiveCircuit_WhoseNextConnectionBringsAUserWithoutTheRole_ShouldTakeThePageAway()
    {
        const string other = "browser-live-no-role@envanex.test";
        await IdentitySeeder.EnsureUserAsync(_fixture.Site.Services, other, BrowserFixture.Password);
        var email = await CreateReaderAsync("replaced");
        await using var line = Line.To(_site.Address);
        await using var visit = await SignInAsync(email, line.Address);
        var circuit = _site.Circuits.Of(email).ShouldHaveSingleItem();

        var tab = await visit.OpenTabAsync("/sign-out");
        await tab.GetByRole(AriaRole.Button, new() { Name = "Oturumu kapat" }).ClickAsync();
        await tab.Locator("#login-email").FillAsync(other);
        await tab.Locator("#login-password").FillAsync(BrowserFixture.Password);
        await tab.GetByRole(AriaRole.Button, new() { Name = "Giriş yap" }).ClickAsync();
        await Expect(tab.GetByText("Bu sayfayı görüntüleme yetkiniz yok.")).ToBeVisibleAsync();
        await Expect(visit.Page.Locator("tbody tr")).ToHaveCountAsync(20);

        line.Drop();

        await Expect(visit.Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Yetkiniz yok");
        await Expect(visit.Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        await Expect(visit.Page.Locator("tbody tr")).ToHaveCountAsync(0);
        await Axe.ShouldFindNothingAsync(visit.Page);
        circuit.Connections.ShouldBe(2);
        circuit.States[^1].User.FindFirst(ClaimTypes.Email)?.Value.ShouldBe(other);

        await visit.Page.GetByRole(AriaRole.Link, new() { Name = "Farklı bir hesapla gir" }).ClickAsync();
        await Expect(visit.Page).ToHaveURLAsync(new Regex("/sign-out$"));
    }

    // The hub hands the user of its own request to the provider at each of these moments. Were one of them to go
    // round it, that circuit would have no check at all.
    [Fact]
    public async Task LiveCircuit_OnStartReconnectAndResume_ShouldSetTheStateThroughTheRevalidatingProvider()
    {
        // On the site with the times that ship: here no session may end.
        var circuits = _fixture.Site.Circuits;
        const string reconnecting = "browser-live-reconnect@envanex.test";
        const string resuming = "browser-live-resume@envanex.test";
        await _fixture.CreateReaderAsync(reconnecting);
        await _fixture.CreateReaderAsync(resuming);

        await using (var line = Line.To(_fixture.Site.Address))
        await using (var visit = await _fixture.OpenAsync(line.Address))
        {
            await visit.SignInAsync(reconnecting, BrowserFixture.Password);
            var circuit = circuits.Of(reconnecting).ShouldHaveSingleItem();
            ShouldHaveSetTheState(circuit, times: 1);

            line.Drop();
            await Eventually.ShouldBeTrueAsync(() => circuit.Connections == 2, "The page did not come back to its circuit.");

            // The hub connects the circuit first, and then sets its user.
            await Eventually.ShouldBeTrueAsync(() => circuit.States.Count > 1, "The hub did not set the user again.");
            ShouldHaveSetTheState(circuit, times: 2);
            await ShouldAnswerAsync(visit.Page);
        }

        // A paused circuit is gone, and its page goes on in a new one. In a window of its own: a page that has
        // reconnected before keeps its connection when it pauses, and cannot resume on it, a fault of Blazor's own script.
        await using (var visit = await _fixture.OpenAsync(_fixture.Site.Address))
        {
            await visit.SignInAsync(resuming, BrowserFixture.Password);

            var paused = circuits.Of(resuming).ShouldHaveSingleItem();

            // The hub answers a pause before it has kept the circuit's state, and a page that asks for it in that
            // time gets none (ComponentHub.PauseCircuit says so).
            (await visit.Page.EvaluateAsync<bool>("() => Blazor.pauseCircuit()")).ShouldBeTrue();
            await Eventually.ShouldBeTrueAsync(() => paused.IsGone, "The circuit did not pause.");
            (await visit.Page.EvaluateAsync<bool>("() => Blazor.resumeCircuit()")).ShouldBeTrue();

            await Eventually.ShouldBeTrueAsync(() => circuits.Of(resuming).Count == 2, "The page did not go on in a new circuit.");
            ShouldHaveSetTheState(circuits.Of(resuming)[1], times: 1);
            await ShouldAnswerAsync(visit.Page);
        }

        static void ShouldHaveSetTheState(WatchedCircuit circuit, int times)
        {
            circuit.Provider.ShouldBeOfType<RevalidatingIdentityAuthenticationStateProvider>();
            circuit.States.Select(state => state.IsSignedIn).ShouldBe(Enumerable.Repeat(true, times));
        }

        static async Task ShouldAnswerAsync(IPage page)
        {
            var list = new ProductListPage(page);
            await list.PageButton(2).ClickAsync();
            await Expect(list.Range).ToHaveTextAsync("21–40 arası, 69 üründen");
        }
    }

    private async Task<string> CreateReaderAsync(string name)
    {
        var email = $"browser-live-{name.ToLowerInvariant()}@envanex.test";
        await _fixture.CreateReaderAsync(email);

        return email;
    }

    private async Task<Visit> SignInAsync(string email, string? address = null)
    {
        var visit = await _fixture.OpenAsync(address ?? _site.Address);
        await visit.SignInAsync(email, BrowserFixture.Password);

        return visit;
    }

    /// <summary>Waits until a count that began now would end well after the one that is running.</summary>
    private static async Task PassMostOfTheIntervalAsync(WatchedCircuit circuit)
    {
        var until = LastCheckOf(circuit) + Interval - TimeSpan.FromSeconds(1);

        if (until - DateTimeOffset.UtcNow is { Ticks: > 0 } rest)
        {
            await Task.Delay(rest);
        }
    }

    private static DateTimeOffset LastCheckOf(WatchedCircuit circuit)
    {
        SessionTimes.TryRead(circuit.States.Last(state => state.IsSignedIn).User, out var times).ShouldBeTrue();

        return times.ValidatedAt;
    }

    /// <summary>
    /// The check that was due next has to see the revocation. Only a machine so slow that this check was over
    /// before the revocation leaves it to the one after.
    /// </summary>
    private static async Task ShouldTurnAnonymousInTimeAsync(WatchedCircuit circuit, DateTimeOffset revokedAt)
    {
        var due = LastCheckOf(circuit) + Interval;

        if (revokedAt >= due)
        {
            due = revokedAt + Interval;
        }

        await Eventually.ShouldBeTrueAsync(() => !circuit.States[^1].IsSignedIn, "The circuit kept its user.");

        circuit.States[^1].At.ShouldBeLessThanOrEqualTo(due + Deadline);
    }

    private static async Task ShouldShowThatTheSessionHasEndedAsync(IPage page)
    {
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("Oturumunuz sona erdi");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToBeFocusedAsync();
        await Expect(page.Locator("tbody tr")).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Giriş yap" })).ToHaveAttributeAsync("href", new Regex("notice=session-ended$"));
    }

    /// <summary>Ends the user's session in the store, and says when that was done.</summary>
    private async Task<DateTimeOffset> RevokeAsync(string email, string revocation)
    {
        if (revocation == "DemoDisable")
        {
            // What an operator does: the next boot has the demo switched off.
            await using var nextBoot = _fixture.StartSite(new Dictionary<string, string?> { ["Demo:Enabled"] = "false" });

            return DateTimeOffset.UtcNow;
        }

        using var scope = _site.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var user = (await users.FindByEmailAsync(email)).ShouldNotBeNull();
        await IdentitySeeder.EnsureRoleAsync(_site.Services, EnvanexRoles.Administrator);

        var result = revocation switch
        {
            "StampChange" => await users.UpdateSecurityStampAsync(user),
            "RoleRemoval" => await users.RemoveFromRoleAsync(user, EnvanexRoles.Viewer),
            "RoleAddition" => await users.AddToRoleAsync(user, EnvanexRoles.Administrator),
            "Deletion" => await users.DeleteAsync(user),
            _ => throw new ArgumentOutOfRangeException(nameof(revocation), revocation, "Not a revocation this test knows."),
        };

        result.Succeeded.ShouldBeTrue();

        return DateTimeOffset.UtcNow;
    }
}
