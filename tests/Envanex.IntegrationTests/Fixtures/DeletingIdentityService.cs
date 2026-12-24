using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication.Models;
using Envanex.Domain.Common;
using Envanex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// The real <see cref="IdentityService"/>, after whose successful credential check the user is
/// deleted by another process, in effect: the interleaving a boot that disables the demo produces
/// while an older process still serves a sign-in.
/// </summary>
/// <remarks>
/// The deletion goes through a <see cref="UserManager{TUser}"/> from a scope of its own, so it
/// commits on its own connection and leaves the request's context, and whatever the credential
/// check left tracked in it, untouched.
/// </remarks>
internal sealed class DeletingIdentityService : IIdentityService
{
    private readonly IdentityService _inner;
    private readonly IServiceScopeFactory _scopeFactory;

    public DeletingIdentityService(IdentityService inner, IServiceScopeFactory scopeFactory)
    {
        _inner = inner;
        _scopeFactory = scopeFactory;
    }

    public async Task<Result<AuthenticatedUser>> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken ct = default)
    {
        var result = await _inner.ValidateCredentialsAsync(email, password, ct);

        if (result.IsFailure)
        {
            return result;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<EnvanexUser>>();

        var user = await userManager.FindByIdAsync(result.Value.Id.ToString())
            ?? throw new InvalidOperationException($"The deletion found no user {result.Value.Id}.");

        var deleted = await userManager.DeleteAsync(user);

        if (!deleted.Succeeded)
        {
            throw new InvalidOperationException(
                $"The deletion failed: {string.Join(", ", deleted.Errors.Select(error => error.Code))}");
        }

        return result;
    }
}
