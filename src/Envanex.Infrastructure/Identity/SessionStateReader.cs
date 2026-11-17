using Envanex.Application.Abstractions.Authentication;
using Envanex.Application.Authentication.Models;
using Microsoft.EntityFrameworkCore;

namespace Envanex.Infrastructure.Identity;

/// <summary>
/// The store read behind every session check, on the cookie and on the circuit.
/// </summary>
/// <remarks>
/// One query and no <c>UserManager</c>: the user's row by its key, with its role names joined in
/// through <c>auth.AspNetUserRoles</c> and <c>auth.AspNetRoles</c>. <c>UserManager</c> would take
/// two round trips, would track the entity, and takes no <see cref="CancellationToken"/>, so a
/// check could not ask the store to abandon a read it no longer waits for.
/// </remarks>
internal sealed class SessionStateReader : ISessionStateReader
{
    private readonly EnvanexIdentityDbContext _context;

    public SessionStateReader(EnvanexIdentityDbContext context)
    {
        _context = context;
    }

    public async Task<SessionUserState?> ReadAsync(Guid userId, CancellationToken ct)
    {
        var row = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new
            {
                user.SecurityStamp,
                Roles = (
                    from userRole in _context.UserRoles
                    join role in _context.Roles on userRole.RoleId equals role.Id
                    where userRole.UserId == user.Id && role.Name != null
                    select role.Name!)
                    .ToList(),
            })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : new SessionUserState(row.SecurityStamp, row.Roles);
    }
}
