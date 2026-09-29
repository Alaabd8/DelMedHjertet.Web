using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Users;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Users;

public class UserRepository(DelMedHjertetDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.UserProfiles.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetByIdentityUserIdAsync(string identityUserId,
        CancellationToken cancellationToken = default) =>
        db.UserProfiles.FirstOrDefaultAsync(user => user.IdentityUserId == identityUserId, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        db.UserProfiles.Add(user);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        db.UserProfiles.Update(user);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        var account = await db.Users.FirstOrDefaultAsync(
            account => account.Id == user.IdentityUserId, cancellationToken);

        // Brugerens egne reservationer skal væk først, fordi fremmednøglen ikke kan have cascade
        // (se ReservationConfiguration). Reservationer på brugerens annoncer slettes af cascade fra annoncen.
        var ownReservations = await db.Reservations
            .Where(reservation => reservation.ReservedById == user.Id)
            .ToListAsync(cancellationToken);
        db.Reservations.RemoveRange(ownReservations);

        db.UserProfiles.Remove(user);
        if (account is not null)
            db.Users.Remove(account);
        await db.SaveChangesAsync(cancellationToken);
    }
}
