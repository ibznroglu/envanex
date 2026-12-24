using Envanex.Application.Authentication;
using Envanex.Infrastructure.Identity;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Envanex.IntegrationTests.Identity;

/// <summary>
/// The store read behind every session check, against the real Identity tables.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class SessionStateReaderTests
{
    private const string Password = "Envanex-Session-Parola-1";
    private const string InRoleEmail = "session-state-reader-in-role@envanex.test";
    private const string NoRoleEmail = "session-state-reader-no-role@envanex.test";

    private readonly SqlServerFixture _fixture;

    public SessionStateReaderTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    [Fact]
    public async Task ReadAsync_ForAUserInARole_ShouldReturnItsStampAndRoles()
    {
        var userId = await EnsureUserWithRolesAsync(InRoleEmail, EnvanexRoles.Administrator, EnvanexRoles.Viewer);
        var expectedStamp = await ReadStampAsync(userId);

        await using var context = _fixture.CreateIdentityDbContext();
        var state = await new SessionStateReader(context).ReadAsync(userId, CancellationToken.None);

        state.ShouldNotBeNull();
        state.SecurityStamp.ShouldNotBeNullOrEmpty();
        state.SecurityStamp.ShouldBe(expectedStamp);
        state.Roles.ShouldBe([EnvanexRoles.Administrator, EnvanexRoles.Viewer], ignoreOrder: true);
    }

    [Fact]
    public async Task ReadAsync_ForAUserInNoRole_ShouldReturnAnEmptyRoleList()
    {
        var userId = await EnsureUserWithRolesAsync(NoRoleEmail);

        await using var context = _fixture.CreateIdentityDbContext();
        var state = await new SessionStateReader(context).ReadAsync(userId, CancellationToken.None);

        state.ShouldNotBeNull("A user in no role still exists; null would read as a deletion.");
        state.SecurityStamp.ShouldBe(await ReadStampAsync(userId));
        state.Roles.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadAsync_ForAnUnknownId_ShouldReturnNull()
    {
        await using var context = _fixture.CreateIdentityDbContext();

        var state = await new SessionStateReader(context).ReadAsync(Guid.NewGuid(), CancellationToken.None);

        state.ShouldBeNull();
    }

    [Fact]
    public async Task ReadAsync_ShouldNotTrackTheUser()
    {
        var userId = await EnsureUserWithRolesAsync(InRoleEmail, EnvanexRoles.Administrator, EnvanexRoles.Viewer);

        await using var context = _fixture.CreateIdentityDbContext();
        var state = await new SessionStateReader(context).ReadAsync(userId, CancellationToken.None);

        state.ShouldNotBeNull("Control: the read must have found the user, or an empty tracker proves nothing.");
        context.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadAsync_WithACancelledToken_ShouldThrowOperationCanceledException()
    {
        var userId = await EnsureUserWithRolesAsync(NoRoleEmail);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await using var context = _fixture.CreateIdentityDbContext();
        var reader = new SessionStateReader(context);

        var exception = await Record.ExceptionAsync(() => reader.ReadAsync(userId, cancellation.Token));

        exception.ShouldNotBeNull();
        exception.ShouldBeAssignableTo<OperationCanceledException>();
    }

    /// <summary>
    /// Creates the user if it is not there and leaves it in exactly <paramref name="roles"/>.
    /// </summary>
    private async Task<Guid> EnsureUserWithRolesAsync(string email, params string[] roles)
    {
        var services = _fixture.WebApplicationFactory.Services;

        foreach (var role in roles)
        {
            await IdentitySeeder.EnsureRoleAsync(services, role);
        }

        var userId = await IdentitySeeder.EnsureUserAsync(services, email, Password);

        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();
        var user = (await userManager.FindByIdAsync(userId.ToString())).ShouldNotBeNull();
        var current = await userManager.GetRolesAsync(user);

        var toRemove = current.Except(roles, StringComparer.Ordinal).ToList();
        if (toRemove.Count > 0)
        {
            (await userManager.RemoveFromRolesAsync(user, toRemove)).Succeeded.ShouldBeTrue();
        }

        var toAdd = roles.Except(current, StringComparer.Ordinal).ToList();
        if (toAdd.Count > 0)
        {
            (await userManager.AddToRolesAsync(user, toAdd)).Succeeded.ShouldBeTrue();
        }

        return userId;
    }

    private async Task<string?> ReadStampAsync(Guid userId)
    {
        await using var context = _fixture.CreateIdentityDbContext();

        return await context.Users
            .Where(user => user.Id == userId)
            .Select(user => user.SecurityStamp)
            .SingleAsync();
    }
}
