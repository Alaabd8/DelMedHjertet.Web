using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Domain.Entities;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Database;

public class UserRepository(DelMedHjertetDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.UserProfiles.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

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

        db.UserProfiles.Remove(user);
        if (account is not null)
            db.Users.Remove(account);
        await db.SaveChangesAsync(cancellationToken);
    }
}
