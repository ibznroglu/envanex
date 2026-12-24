using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication;
using Envanex.Application.Authentication.Commands;
using Envanex.Application.Authentication.DTOs;
using Envanex.Application.UnitOfMeasures.Commands;
using Envanex.Domain.Common;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Envanex.IntegrationTests.Identity;

/// <summary>
/// The demo account seeder against the real <c>auth</c> tables, and the demo account end to end
/// through a host that seeded it at startup.
/// </summary>
/// <remarks>
/// Every case starts from an empty identity store, and every case that calls
/// <see cref="DemoAccountSeeder.SeedAsync"/> directly builds its own provider after that reset, so
/// the call under test is the only writer the assertions can see. Every case also ends with a reset:
/// every boot with <c>Demo:Enabled=false</c> refuses to start while a marked account holds another
/// role, and several cases here leave one behind on purpose, which would stop every host that a later
/// class boots.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class DemoAccountSeederTests : IAsyncLifetime
{
    private const string DemoEmail = "demo-seeder@envanex.test";

    /// <summary>A marked account at an earlier <c>Demo:Email</c>, as a previous boot left it.</summary>
    private const string PreviousDemoEmail = "demo-seeder-previous@envanex.test";

    /// <summary>An account the seeder has no business with.</summary>
    private const string UnrelatedEmail = "demo-seeder-unrelated@envanex.test";

    /// <summary>
    /// The address the shipped <c>appsettings.json</c> carries. The end-to-end case overrides only
    /// what the plan names — the switch and the password — so it logs in as the shipped address.
    /// </summary>
    private const string ShippedDemoEmail = "demo@envanex.local";

    private const string UnitOfMeasuresPath = "/api/unit-of-measures";

    private const string WrongPassword = "Envanex-Yanlis-Parola-9";

    /// <summary>The marker claim as <see cref="ReadAccountAsync"/> renders a claim.</summary>
    private const string MarkerClaim = DemoAccountMarker.ClaimType + "=" + DemoAccountMarker.ClaimValue;

    private readonly SqlServerFixture _fixture;

    public DemoAccountSeederTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetIdentityAsync();

    public Task DisposeAsync() => _fixture.ResetIdentityAsync();

    [Fact]
    public async Task SeedAsync_WhenDemoIsDisabled_ShouldSeedTheRolesButNotTheAccount()
    {
        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue();
        (await ReadRoleNamesAsync()).ShouldBe([EnvanexRoles.Administrator, EnvanexRoles.Viewer]);
        (await CountUsersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsEnabled_ShouldCreateTheAccountInTheViewerRole()
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue();
        (await ReadRolesOfAsync(provider, DemoEmail)).ShouldBe([EnvanexRoles.Viewer]);
    }

    [Fact]
    public async Task SeedAsync_CalledTwice_ShouldSucceedAndShouldNotDuplicateTheAccount()
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var first = await DemoAccountSeeder.SeedAsync(provider);
        var second = await DemoAccountSeeder.SeedAsync(provider);

        first.IsSuccess.ShouldBeTrue();
        second.IsSuccess.ShouldBeTrue();
        (await CountUsersAsync()).ShouldBe(1);
        (await ReadRolesOfAsync(provider, DemoEmail)).ShouldBe([EnvanexRoles.Viewer]);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsEnabledWithABlankPassword_ShouldThrow()
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, password: string.Empty);

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => DemoAccountSeeder.SeedAsync(provider));

        exception.Message.ShouldContain("Demo:Password");
        exception.Message.ShouldContain("is not configured");

        // Checked before any write, so a misconfigured host leaves nothing behind — not even roles.
        (await ReadRoleNamesAsync()).ShouldBeEmpty();
        (await CountUsersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsEnabledWithAPolicyViolatingPassword_ShouldThrow()
    {
        // Too short and no upper-case letter: two of the policy AddEnvanexIdentity declares.
        const string policyViolatingPassword = "tooshort1";

        await using var provider = BuildProvider(enabled: true, DemoEmail, policyViolatingPassword);

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => DemoAccountSeeder.SeedAsync(provider));

        exception.Message.ShouldContain("PasswordTooShort");
        exception.Message.ShouldContain("PasswordRequiresUpper");
        exception.Message.ShouldNotContain(policyViolatingPassword);

        (await ReadRoleNamesAsync()).ShouldBeEmpty();
        (await CountUsersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsEnabledWithAnInvalidEmail_ShouldReturnFailure()
    {
        // RequireUniqueEmail = true is what makes Identity validate the address at all.
        const string invalidEmail = "not-an-email";

        await using var provider = BuildProvider(enabled: true, invalidEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("DemoAccount.CreateFailed");
        result.Error.Message.ShouldContain("InvalidEmail");
        result.Error.Message.ShouldNotContain(SqlServerFixture.SeededPassword);

        (await CountUsersAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_WhenTheDemoAccountAlreadyHoldsAnotherRole_ShouldFailAndLeaveItsRolesUnchanged()
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        await IdentitySeeder.EnsureRoleAsync(provider, EnvanexRoles.Administrator);
        await IdentitySeeder.CreateUserAsync(provider, DemoEmail, SqlServerFixture.SeededPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(provider, DemoEmail, EnvanexRoles.Administrator);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("DemoAccount.HasOtherRoles");
        result.Error.Message.ShouldContain(DemoEmail);
        result.Error.Message.ShouldContain(EnvanexRoles.Administrator);
        result.Error.Message.ShouldNotContain(SqlServerFixture.SeededPassword);

        (await ReadRolesOfAsync(provider, DemoEmail)).ShouldBe([EnvanexRoles.Administrator]);

        // Refused before any write, so not even the Viewer role was seeded.
        (await ReadRoleNamesAsync()).ShouldBe([EnvanexRoles.Administrator]);
    }

    [Fact]
    public async Task Host_WhenDemoSeedingFails_ShouldNotStart()
    {
        // Constructed here, after InitializeAsync's reset. The address fails Identity's email
        // validation, so seeding returns DemoAccount.CreateFailed and SeedIdentityAsync throws.
        await using var factory = new EnvanexWebApplicationFactory(
            _fixture.ConnectionString,
            "Testing",
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["Demo:Enabled"] = "true",
                ["Demo:Password"] = SqlServerFixture.SeededPassword,
                ["Demo:Email"] = "not-an-email",
            });

        var exception = Record.Exception(() => factory.CreateClient());

        exception.ShouldNotBeNull("The host started although demo seeding failed.");

        var chain = ExceptionChain(exception).ToList();
        var seedingFailure = chain
            .OfType<InvalidOperationException>()
            .FirstOrDefault(candidate => candidate.Message.Contains("DemoAccount.CreateFailed", StringComparison.Ordinal))
            .ShouldNotBeNull(
                "No InvalidOperationException naming DemoAccount.CreateFailed in the chain: " +
                string.Join(" -> ", chain.Select(link => link.GetType().FullName)));

        seedingFailure.Message.ShouldNotContain(SqlServerFixture.SeededPassword);
    }

    [Fact]
    public async Task DemoAccount_ShouldBeAbleToReadButNotWrite()
    {
        // Constructed here, after InitializeAsync's reset, so the reset cannot delete what this
        // host seeds at startup.
        await using var factory = new EnvanexWebApplicationFactory(
            _fixture.ConnectionString,
            "Testing",
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["Demo:Enabled"] = "true",
                ["Demo:Password"] = SqlServerFixture.SeededPassword,
            });

        using var client = factory.CreateClient();

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginCommand(ShippedDemoEmail, SqlServerFixture.SeededPassword));

        login.StatusCode.ShouldBe(HttpStatusCode.OK, await login.Content.ReadAsStringAsync());

        var body = (await login.Content.ReadFromJsonAsync<AuthenticationResponse>()).ShouldNotBeNull();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);

        using var read = await client.GetAsync(UnitOfMeasuresPath);
        using var write = await client.PostAsJsonAsync(
            UnitOfMeasuresPath, new CreateUnitOfMeasureCommand("DEMO-W", "Demo Write", null, 1m));

        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        write.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsEnabled_ShouldCreateTheAccountMarkedLockoutDisabledAndInViewer()
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));

        var account = (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull();
        account.Claims.ShouldBe([MarkerClaim]);
        account.LockoutEnabled.ShouldBeFalse("The demo account was left lockable, so anyone could lock it out.");
        account.Roles.ShouldBe([EnvanexRoles.Viewer]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SeedAsync_WhenAnUnmarkedAccountHoldsTheDemoEmail_ShouldFailWithNotMarkedAndChangeNothing(bool inViewer)
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        await IdentitySeeder.CreateUserAsync(provider, DemoEmail, SqlServerFixture.SeededPassword);

        if (inViewer)
        {
            await IdentitySeeder.EnsureRoleAsync(provider, EnvanexRoles.Viewer);
            await IdentitySeeder.EnsureUserInRoleAsync(provider, DemoEmail, EnvanexRoles.Viewer);
        }

        var before = await SnapshotAsync();

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsFailure.ShouldBeTrue("An unmarked account at Demo:Email was adopted as the demo account.");
        result.Error.Code.ShouldBe("DemoAccount.NotMarked");
        result.Error.Message.ShouldContain(DemoEmail);
        result.Error.Message.ShouldNotContain(SqlServerFixture.SeededPassword);

        // Refused before any write, roles included.
        (await SnapshotAsync()).ShouldBe(before, "The refused boot wrote something.");
        (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull().Claims.ShouldBeEmpty("The unmarked account was marked.");
    }

    [Fact]
    public async Task SeedAsync_WhenTheMarkedAccountExists_ShouldConvergeItToViewerWithLockoutDisabled()
    {
        // Marked, but in no role and lockable, as a boot that failed after marking it could have
        // left it before the lifecycle ran in one transaction.
        var accountId = await CreateMarkedAccountAsync(DemoEmail);
        (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull().LockoutEnabled.ShouldBeTrue("Control: the account must start lockable.");

        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));

        var account = await ShouldBeTheDemoAccountAsync(DemoEmail);
        account.Id.ShouldBe(accountId, "The marked account was replaced rather than converged.");
    }

    [Fact]
    public async Task SeedAsync_WhenTheMarkedAccountExists_ShouldLeaveItsPasswordUnchanged()
    {
        // Today's behaviour, pinned until the demo password is decided (OQ-1): an earlier boot
        // created the account with one password, and the configured password has since changed.
        const string firstPassword = "Envanex-Ilk-Demo-Parola-1";

        await SeedNormallyAsync(enabled: true, DemoEmail, firstPassword);
        var before = (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull();

        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));
        (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull().PasswordHash.ShouldBe(before.PasswordHash);

        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var user = (await userManager.FindByEmailAsync(DemoEmail)).ShouldNotBeNull();

        (await userManager.CheckPasswordAsync(user, firstPassword)).ShouldBeTrue("The existing password no longer signs in.");
        (await userManager.CheckPasswordAsync(user, SqlServerFixture.SeededPassword))
            .ShouldBeFalse("The boot replaced the existing account's password.");
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsDisabled_ShouldDeleteEveryMarkedAccountWithItsClaimsRolesAndRefreshTokens()
    {
        var inViewer = await CreateMarkedAccountAsync(PreviousDemoEmail, EnvanexRoles.Viewer);
        var inNoRole = await CreateMarkedAccountAsync(DemoEmail);
        await IssueRefreshTokenAsync(inViewer);
        await IssueRefreshTokenAsync(inNoRole);

        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));

        Guid[] deleted = [inViewer, inNoRole];

        await using var context = _fixture.CreateIdentityDbContext();
        (await context.Users.CountAsync(user => deleted.Contains(user.Id))).ShouldBe(0);
        (await context.UserClaims.CountAsync(claim => deleted.Contains(claim.UserId))).ShouldBe(0);
        (await context.UserRoles.CountAsync(userRole => deleted.Contains(userRole.UserId))).ShouldBe(0);
        (await context.RefreshTokens.CountAsync(token => deleted.Contains(token.UserId))).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsDisabled_ShouldNotTouchAnUnmarkedAccountAtTheDemoEmail()
    {
        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);

        // Roles first, so that the only thing the boot could still write is the account.
        await IdentityRoleSeeder.EnsureRolesAsync(provider);
        var accountId = await IdentitySeeder.CreateUserAsync(provider, DemoEmail, SqlServerFixture.SeededPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(provider, DemoEmail, EnvanexRoles.Viewer);
        await IssueRefreshTokenAsync(accountId);

        var before = await SnapshotAsync();

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));
        (await SnapshotAsync()).ShouldBe(before, "A disabled boot changed an unmarked account at Demo:Email.");
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsDisabledAndAMarkedAccountHoldsAnotherRole_ShouldFailAndChangeNothing()
    {
        await CreateMarkedAccountAsync(PreviousDemoEmail, EnvanexRoles.Administrator);

        // A second marked account, which the boot would delete if it wrote anything.
        await CreateMarkedAccountAsync(DemoEmail);

        var before = await SnapshotAsync();

        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsFailure.ShouldBeTrue("A marked account holding another role was deleted.");
        result.Error.Code.ShouldBe("DemoAccount.HasOtherRoles");
        result.Error.Message.ShouldContain(PreviousDemoEmail);
        result.Error.Message.ShouldContain(EnvanexRoles.Administrator);

        // Refused before any write, roles included: Viewer was never seeded.
        (await SnapshotAsync()).ShouldBe(before, "The refused boot wrote something.");
    }

    [Fact]
    public async Task SeedAsync_WhenDemoIsDisabledAndNoMarkedAccountExists_ShouldSucceed()
    {
        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);
        var unrelated = await IdentitySeeder.CreateUserAsync(provider, UnrelatedEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));
        (await ReadRoleNamesAsync()).ShouldBe([EnvanexRoles.Administrator, EnvanexRoles.Viewer]);
        (await ReadAccountAsync(UnrelatedEmail)).ShouldNotBeNull().Id.ShouldBe(unrelated);
        (await CountUsersAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task SeedAsync_WhenDemoEmailChanged_ShouldCreateTheNewAccountAndDeleteThePreviousOne()
    {
        await SeedNormallyAsync(enabled: true, PreviousDemoEmail, SqlServerFixture.SeededPassword);
        var previous = (await ReadAccountAsync(PreviousDemoEmail)).ShouldNotBeNull();
        await IssueRefreshTokenAsync(previous.Id);

        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));
        (await ReadAccountAsync(PreviousDemoEmail)).ShouldBeNull("The previous demo account outlived the change of address.");
        await ShouldBeTheDemoAccountAsync(DemoEmail);

        await using var context = _fixture.CreateIdentityDbContext();
        (await context.RefreshTokens.CountAsync(token => token.UserId == previous.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task SeedAsync_WhenAPreviousMarkedAccountHoldsAnotherRole_ShouldFailAndChangeNothing()
    {
        await CreateMarkedAccountAsync(PreviousDemoEmail, EnvanexRoles.Administrator);
        var before = await SnapshotAsync();

        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsFailure.ShouldBeTrue("A previous demo account holding another role was deleted.");
        result.Error.Code.ShouldBe("DemoAccount.HasOtherRoles");
        result.Error.Message.ShouldContain(PreviousDemoEmail);
        result.Error.Message.ShouldContain(EnvanexRoles.Administrator);
        result.Error.Message.ShouldNotContain(SqlServerFixture.SeededPassword);

        (await SnapshotAsync()).ShouldBe(before, "The refused boot wrote something.");
    }

    [Fact]
    public async Task SeedAsync_WhenAPreviousMarkedAccountHoldsNoRole_ShouldDeleteIt()
    {
        await CreateMarkedAccountAsync(PreviousDemoEmail);

        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue(Describe(result));
        (await ReadAccountAsync(PreviousDemoEmail)).ShouldBeNull("A previous demo account in no role was kept.");
        await ShouldBeTheDemoAccountAsync(DemoEmail);
    }

    [Theory]
    [InlineData(nameof(DemoSeederStep.Create), nameof(DemoSeederFailureKind.IdentityResultFailure))]
    [InlineData(nameof(DemoSeederStep.Create), nameof(DemoSeederFailureKind.Exception))]
    [InlineData(nameof(DemoSeederStep.Mark), nameof(DemoSeederFailureKind.IdentityResultFailure))]
    [InlineData(nameof(DemoSeederStep.Mark), nameof(DemoSeederFailureKind.Exception))]
    [InlineData(nameof(DemoSeederStep.LockoutOff), nameof(DemoSeederFailureKind.IdentityResultFailure))]
    [InlineData(nameof(DemoSeederStep.LockoutOff), nameof(DemoSeederFailureKind.Exception))]
    [InlineData(nameof(DemoSeederStep.AddToRole), nameof(DemoSeederFailureKind.IdentityResultFailure))]
    [InlineData(nameof(DemoSeederStep.AddToRole), nameof(DemoSeederFailureKind.Exception))]
    [InlineData(nameof(DemoSeederStep.Delete), nameof(DemoSeederFailureKind.IdentityResultFailure))]
    [InlineData(nameof(DemoSeederStep.Delete), nameof(DemoSeederFailureKind.Exception))]
    public async Task SeedAsync_WhenAnEnabledBootFailsAtAStep_ShouldRollBackEveryWriteAndARetryShouldConverge(string step, string kind)
    {
        var failingStep = Enum.Parse<DemoSeederStep>(step);
        var failureKind = Enum.Parse<DemoSeederFailureKind>(kind);

        // A previous demo account, with a refresh token, as an earlier boot at another address left
        // it. Its deletion is the boot's first write, so every step's failure has a write before it
        // or is that write.
        await SeedNormallyAsync(enabled: true, PreviousDemoEmail, SqlServerFixture.SeededPassword);
        var previous = (await ReadAccountAsync(PreviousDemoEmail)).ShouldNotBeNull();
        await IssueRefreshTokenAsync(previous.Id);

        var before = await SnapshotAsync();
        var failure = new DemoSeederFailure(failingStep, failureKind);

        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword, failure);

        await ShouldFailAsInjectedAsync(provider, failureKind, ExpectedErrorCode(failingStep));

        (await SnapshotAsync()).ShouldBe(before, $"The boot that failed at {failingStep} left a write behind.");
        (await ReadAccountAsync(DemoEmail)).ShouldBeNull("The boot that failed left an account at Demo:Email.");

        // A retry on the same provider, which is what the next call in this process makes.
        failure.Armed = false;

        var retry = await DemoAccountSeeder.SeedAsync(provider);

        retry.IsSuccess.ShouldBeTrue(Describe(retry));
        (await ReadAccountAsync(PreviousDemoEmail)).ShouldBeNull("The retry kept the previous demo account.");
        await ShouldBeTheDemoAccountAsync(DemoEmail);

        // The next boot finds nothing left to do.
        var converged = await SnapshotAsync();

        await SeedNormallyAsync(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);

        (await SnapshotAsync()).ShouldBe(converged, "A boot after the retry converged wrote something.");
    }

    [Theory]
    [InlineData(nameof(DemoSeederFailureKind.IdentityResultFailure))]
    [InlineData(nameof(DemoSeederFailureKind.Exception))]
    public async Task SeedAsync_WhenADisabledBootFailsAtItsSecondDeletion_ShouldRestoreEveryMarkedAccountAndARetryShouldConverge(string kind)
    {
        var failureKind = Enum.Parse<DemoSeederFailureKind>(kind);

        var first = await CreateMarkedAccountAsync(PreviousDemoEmail, EnvanexRoles.Viewer);
        var second = await CreateMarkedAccountAsync(DemoEmail);
        await IssueRefreshTokenAsync(first);
        await IssueRefreshTokenAsync(second);

        // Roles first: the boot commits them on their own, and the snapshot must see only the
        // lifecycle's writes.
        await SeedRolesAsync();

        var before = await SnapshotAsync();
        var failure = new DemoSeederFailure(DemoSeederStep.Delete, failureKind, callNumber: 2);

        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword, failure);

        await ShouldFailAsInjectedAsync(provider, failureKind, "DemoAccount.DeleteFailed");

        (await SnapshotAsync()).ShouldBe(before, "The first deletion outlived the failure of the second.");

        failure.Armed = false;

        var retry = await DemoAccountSeeder.SeedAsync(provider);

        retry.IsSuccess.ShouldBeTrue(Describe(retry));
        (await CountUsersAsync()).ShouldBe(0, "The retry left a marked account behind.");
    }

    [Theory]
    [InlineData(nameof(DemoSeederStep.Delete))]
    [InlineData(nameof(DemoSeederStep.LockoutOff))]
    [InlineData(nameof(DemoSeederStep.AddToRole))]
    public async Task SeedAsync_WhenAServingWriteChangesTheAccountBetweenTheReadAndTheStep_ShouldFailWithoutCommittingAndConvergeOnTheNextBoot(string step)
    {
        var failingStep = Enum.Parse<DemoSeederStep>(step);
        var enabled = failingStep != DemoSeederStep.Delete;

        // Each setup makes the failing step the boot's first write on the account's row, and no
        // other marked account exists: had the boot already written that row, the serving write
        // would wait on the boot's lock while the boot waits for it.
        Guid accountId;

        switch (failingStep)
        {
            case DemoSeederStep.Delete:
                // A disabled boot's deletion of the only marked account.
                accountId = await CreateMarkedAccountAsync(DemoEmail, EnvanexRoles.Viewer);
                break;

            case DemoSeederStep.LockoutOff:
                // Already in Viewer and still lockable, so no AddToRole follows.
                accountId = await CreateMarkedAccountAsync(DemoEmail, EnvanexRoles.Viewer);
                break;

            case DemoSeederStep.AddToRole:
                // In no role with lockout already off, so no LockoutOff precedes.
                accountId = await CreateMarkedAccountAsync(DemoEmail);
                await DisableLockoutAsync(DemoEmail);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(step), step, "Not a step this theory sets up.");
        }

        await SeedRolesAsync();

        var before = (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull();
        before.AccessFailedCount.ShouldBe(0);

        var failure = new DemoSeederFailure(failingStep, DemoSeederFailureKind.ServingWriteBefore);

        await using (var provider = BuildProvider(enabled, DemoEmail, SqlServerFixture.SeededPassword, failure))
        {
            var result = await DemoAccountSeeder.SeedAsync(provider);

            result.IsFailure.ShouldBeTrue($"The boot succeeded although a serving write changed the account before its {failingStep}.");
            result.Error.Code.ShouldBe(ExpectedErrorCode(failingStep));
            result.Error.Message.ShouldContain("ConcurrencyFailure");
            result.Error.Message.ShouldNotContain(SqlServerFixture.SeededPassword);
        }

        // The boot committed nothing, so the account is as the serving write left it.
        var after = (await ReadAccountAsync(DemoEmail)).ShouldNotBeNull("The failed boot's deletion was committed.");
        after.Id.ShouldBe(accountId);
        after.AccessFailedCount.ShouldBe(1, "Control: the serving write did not land.");
        after.LockoutEnabled.ShouldBe(before.LockoutEnabled, "The failed boot's lockout change was committed.");
        after.Roles.ShouldBe(before.Roles, "The failed boot's role change was committed.");
        after.Claims.ShouldBe(before.Claims);

        // The next boot, with no new conflict, converges.
        await SeedNormallyAsync(enabled, DemoEmail, SqlServerFixture.SeededPassword);

        if (enabled)
        {
            (await ShouldBeTheDemoAccountAsync(DemoEmail)).Id.ShouldBe(accountId);
        }
        else
        {
            (await ReadAccountAsync(DemoEmail)).ShouldBeNull("The next disabled boot kept the marked account.");
        }
    }

    [Fact]
    public async Task LifecycleScope_TheUserManagersStore_ShouldShareTheScopesIdentityContext()
    {
        await using var provider = BuildProvider(enabled: true, DemoEmail, SqlServerFixture.SeededPassword);
        await using var scope = provider.CreateAsyncScope();

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var store = scope.ServiceProvider.GetRequiredService<IUserStore<EnvanexUser>>();
        var context = scope.ServiceProvider.GetRequiredService<EnvanexIdentityDbContext>();

        // UserManager.Store is protected internal, so it is read by reflection.
        var managersStore = typeof(UserManager<EnvanexUser>)
            .GetProperty("Store", BindingFlags.Instance | BindingFlags.NonPublic)
            .ShouldNotBeNull("UserManager has no Store property to read.")
            .GetValue(userManager);

        managersStore.ShouldBeSameAs(store, "The manager was built with another store than the scope's.");

        var userStore = (UserStore<EnvanexUser, IdentityRole<Guid>, EnvanexIdentityDbContext, Guid, IdentityUserClaim<Guid>,
            IdentityUserRole<Guid>, IdentityUserLogin<Guid>, IdentityUserToken<Guid>, IdentityRoleClaim<Guid>,
            IdentityUserPasskey<Guid>>)store;

        userStore.Context.ShouldBeSameAs(
            context,
            "The manager's store writes through another context than the scope's, so the lifecycle transaction would not hold its writes.");
    }

    [Fact]
    public async Task DemoAccount_AfterFiveWrongPasswords_ShouldStillSignIn()
    {
        // Constructed here, after InitializeAsync's reset, so the reset cannot delete what this
        // host seeds at startup. Real clock: Identity stamps lockouts on the system clock anyway.
        await using var factory = CreateDemoHost();
        using var client = factory.CreateClient();

        var attempts = factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value.Lockout.MaxFailedAccessAttempts;
        attempts.ShouldBe(5, "Control: the lockout threshold is no longer five, so this case's name no longer says what it does.");

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            using var wrong = await client.PostAsJsonAsync("/api/auth/login", new LoginCommand(ShippedDemoEmail, WrongPassword));

            wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using var login = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginCommand(ShippedDemoEmail, SqlServerFixture.SeededPassword));

        login.StatusCode.ShouldBe(HttpStatusCode.OK, "Five wrong passwords locked the shared demo account out.");
    }

    [Fact]
    public async Task DemoAccount_SignedInThroughTheForm_ShouldCarryTheMarkerClaimInItsCookie()
    {
        await using var factory = CreateDemoHost();
        using var client = CookieAuthHelper.CreateNonRedirectingClient(factory);

        var token = await CookieAuthHelper.ReadAntiforgeryTokenAsync(client, CookieAuthHelper.LoginPath);

        using var response = await CookieAuthHelper.PostLoginFormAsync(
            client, token, ShippedDemoEmail, SqlServerFixture.SeededPassword);

        response.StatusCode.ShouldBe(HttpStatusCode.Found, "Control: the demo account must sign in through the form.");

        var ticket = CookieAuthHelper.ReadAuthTicket(factory, response);

        ticket.Principal.HasClaim(DemoAccountMarker.ClaimType, DemoAccountMarker.ClaimValue).ShouldBeTrue(
            "The demo account's cookie does not carry the marker claim, so nothing reading the cookie can tell it is the demo.");
    }

    private async Task<IReadOnlyList<string>> ReadRoleNamesAsync()
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Roles
            .Select(role => role.Name!)
            .OrderBy(name => name)
            .ToListAsync();
    }

    private async Task<int> CountUsersAsync()
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Users.CountAsync();
    }

    private static async Task<IReadOnlyList<string>> ReadRolesOfAsync(IServiceProvider provider, string email)
    {
        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

        var user = (await userManager.FindByEmailAsync(email))
            .ShouldNotBeNull($"No user with the email '{email}' was seeded.");

        return [.. await userManager.GetRolesAsync(user)];
    }

    /// <summary>
    /// The exception and everything it wraps, depth first, following every inner exception of an
    /// <see cref="AggregateException"/> as well as <see cref="Exception.InnerException"/>.
    /// </summary>
    private static IEnumerable<Exception> ExceptionChain(Exception exception)
    {
        yield return exception;

        IEnumerable<Exception> inner = exception is AggregateException aggregate
            ? aggregate.InnerExceptions
            : exception.InnerException is null ? [] : [exception.InnerException];

        foreach (var link in inner.SelectMany(ExceptionChain))
        {
            yield return link;
        }
    }

    private ServiceProvider BuildProvider(bool enabled, string email, string password, DemoSeederFailure? failure = null)
        => DemoSeederProvider.Build(_fixture.ConnectionString, enabled, email, password, failure);

    private static string Describe(Result result)
        => result.IsSuccess ? "Succeeded" : $"{result.Error.Code}: {result.Error.Message}";

    private static string ExpectedErrorCode(DemoSeederStep step) => step switch
    {
        DemoSeederStep.Create => "DemoAccount.CreateFailed",
        DemoSeederStep.Mark => "DemoAccount.MarkFailed",
        DemoSeederStep.LockoutOff => "DemoAccount.LockoutUpdateFailed",
        DemoSeederStep.AddToRole => "DemoAccount.AddToRoleFailed",
        DemoSeederStep.Delete => "DemoAccount.DeleteFailed",
        _ => throw new ArgumentOutOfRangeException(nameof(step), step, "Not a lifecycle step."),
    };

    /// <summary>
    /// A SHA-256 prefix of <paramref name="value"/>: enough to tell two values apart, and nothing a
    /// failing assertion can print a hash or a stamp through.
    /// </summary>
    private static string Fingerprint(string? value)
        => value is null ? "null" : Fingerprint(Encoding.UTF8.GetBytes(value));

    private static string Fingerprint(byte[] value) => Convert.ToHexString(SHA256.HashData(value))[..16];

    /// <summary>
    /// The seeder's call on <paramref name="provider"/> ends as the injected failure says: the
    /// step's error code, carrying the injected code, or the injected exception escaping.
    /// </summary>
    private static async Task ShouldFailAsInjectedAsync(ServiceProvider provider, DemoSeederFailureKind kind, string expectedCode)
    {
        if (kind == DemoSeederFailureKind.Exception)
        {
            var exception = await Should.ThrowAsync<InvalidOperationException>(() => DemoAccountSeeder.SeedAsync(provider));

            exception.Message.ShouldStartWith(FailingDemoUserManager.InjectedExceptionMessage);

            return;
        }

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsFailure.ShouldBeTrue("The boot succeeded although a step failed.");
        result.Error.Code.ShouldBe(expectedCode);
        result.Error.Message.ShouldContain(FailingDemoUserManager.InjectedFailureCode);
        result.Error.Message.ShouldNotContain(SqlServerFixture.SeededPassword);
    }

    /// <summary>A host that seeds the demo account at startup, at the shipped address.</summary>
    private EnvanexWebApplicationFactory CreateDemoHost()
        => new(
            _fixture.ConnectionString,
            "Testing",
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["Demo:Enabled"] = "true",
                ["Demo:Password"] = SqlServerFixture.SeededPassword,
            });

    /// <summary>A boot with these settings, on a provider of its own, that must succeed.</summary>
    private async Task SeedNormallyAsync(bool enabled, string email, string password)
    {
        await using var provider = BuildProvider(enabled, email, password);

        var result = await DemoAccountSeeder.SeedAsync(provider);

        result.IsSuccess.ShouldBeTrue($"Control: the boot for '{email}' failed: {Describe(result)}");
    }

    private async Task SeedRolesAsync()
    {
        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);

        await IdentityRoleSeeder.EnsureRolesAsync(provider);
    }

    /// <summary>
    /// A user carrying the marker claim, in exactly <paramref name="roles"/>, lockable as every new
    /// user is: what an earlier build's boot, or a boot that failed half way, could have left.
    /// </summary>
    private async Task<Guid> CreateMarkedAccountAsync(string email, params string[] roles)
    {
        await using var provider = BuildProvider(enabled: false, email, SqlServerFixture.SeededPassword);

        var userId = await IdentitySeeder.CreateUserAsync(provider, email, SqlServerFixture.SeededPassword);

        using (var scope = provider.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
            var user = (await userManager.FindByIdAsync(userId.ToString())).ShouldNotBeNull();

            (await userManager.AddClaimAsync(user, DemoAccountMarker.CreateClaim())).Succeeded.ShouldBeTrue();
        }

        foreach (var role in roles)
        {
            await IdentitySeeder.EnsureRoleAsync(provider, role);
            await IdentitySeeder.EnsureUserInRoleAsync(provider, email, role);
        }

        return userId;
    }

    private async Task DisableLockoutAsync(string email)
    {
        await using var provider = BuildProvider(enabled: false, email, SqlServerFixture.SeededPassword);
        using var scope = provider.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var user = (await userManager.FindByEmailAsync(email)).ShouldNotBeNull();

        (await userManager.SetLockoutEnabledAsync(user, false)).Succeeded.ShouldBeTrue();
    }

    private async Task IssueRefreshTokenAsync(Guid userId)
    {
        await using var provider = BuildProvider(enabled: false, DemoEmail, SqlServerFixture.SeededPassword);
        using var scope = provider.CreateScope();

        var issued = await scope.ServiceProvider.GetRequiredService<IRefreshTokenService>().IssueAsync(userId);

        issued.IsSuccess.ShouldBeTrue($"Control: no refresh token was issued: {issued.Error.Code}");
    }

    /// <summary>
    /// The demo account at <paramref name="email"/> as an enabled boot leaves it: marked, lockout
    /// disabled, in <see cref="EnvanexRoles.Viewer"/>.
    /// </summary>
    private async Task<AccountState> ShouldBeTheDemoAccountAsync(string email)
    {
        var account = (await ReadAccountAsync(email)).ShouldNotBeNull($"No demo account at '{email}'.");

        account.Claims.ShouldBe([MarkerClaim]);
        account.LockoutEnabled.ShouldBeFalse("The demo account is lockable.");
        account.Roles.ShouldBe([EnvanexRoles.Viewer]);

        return account;
    }

    /// <summary>The account at <paramref name="email"/>, read through a context of its own, or null.</summary>
    private async Task<AccountState?> ReadAccountAsync(string email)
    {
        await using var context = _fixture.CreateIdentityDbContext();

        var user = await context.Users.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Email == email);

        if (user is null)
        {
            return null;
        }

        var claims = await context.UserClaims
            .Where(claim => claim.UserId == user.Id)
            .Select(claim => claim.ClaimType + "=" + claim.ClaimValue)
            .ToListAsync();

        var roles = await context.UserRoles
            .Where(userRole => userRole.UserId == user.Id)
            .Join(context.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name!)
            .ToListAsync();

        return new AccountState(
            user.Id,
            user.LockoutEnabled,
            user.AccessFailedCount,
            Fingerprint(user.PasswordHash),
            [.. claims.Order(StringComparer.Ordinal)],
            [.. roles.Order(StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Every row of the roles, users, user claims, user roles and refresh tokens, each rendered with
    /// every column a lifecycle write can change. Hashes and stamps appear as fingerprints only.
    /// </summary>
    private async Task<IReadOnlyList<string>> SnapshotAsync()
    {
        await using var context = _fixture.CreateIdentityDbContext();

        var rows = new List<string>();

        rows.AddRange((await context.Roles.AsNoTracking().ToListAsync())
            .Select(role => $"role {role.Id} {role.Name} {Fingerprint(role.ConcurrencyStamp)}"));

        rows.AddRange((await context.Users.AsNoTracking().ToListAsync())
            .Select(user =>
                $"user {user.Id} {user.UserName} {user.Email} hash={Fingerprint(user.PasswordHash)} " +
                $"security={Fingerprint(user.SecurityStamp)} concurrency={Fingerprint(user.ConcurrencyStamp)} " +
                $"lockout={user.LockoutEnabled} end={user.LockoutEnd:O} failed={user.AccessFailedCount}"));

        rows.AddRange((await context.UserClaims.AsNoTracking().ToListAsync())
            .Select(claim => $"claim {claim.Id} {claim.UserId} {claim.ClaimType}={claim.ClaimValue}"));

        rows.AddRange((await context.UserRoles.AsNoTracking().ToListAsync())
            .Select(userRole => $"user-role {userRole.UserId} {userRole.RoleId}"));

        rows.AddRange((await context.RefreshTokens.AsNoTracking().ToListAsync())
            .Select(token =>
                $"token {token.Id} {token.UserId} {token.FamilyId} hash={Fingerprint(token.TokenHash)} " +
                $"rotated={token.RotatedAt:O} revoked={token.RevokedAt:O}"));

        return [.. rows.Order(StringComparer.Ordinal)];
    }

    /// <summary>One account as the store holds it; the password hash as a fingerprint.</summary>
    private sealed record AccountState(
        Guid Id,
        bool LockoutEnabled,
        int AccessFailedCount,
        string PasswordHash,
        IReadOnlyList<string> Claims,
        IReadOnlyList<string> Roles);
}
