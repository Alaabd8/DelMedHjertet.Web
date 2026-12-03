using DelMedHjertet.Application.Users;
using DelMedHjertet.Domain.Users;
using DelMedHjertet.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DelMedHjertet.Infrastructure.Users;

public class IdentityUserRegistration(
    UserManager<ApplicationUser> users,
    DelMedHjertetDbContext db,
    IUserRepository userRepository) : IUserRegistration
{
    public async Task<RegistrationResult> CreateAsync(User profile, string email, string password,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var account = new ApplicationUser { Id = profile.IdentityUserId, UserName = email, Email = email };
        try
        {
            var result = await users.CreateAsync(account, password);
            if (!result.Succeeded)
                return RegistrationResult.Failure(result.Errors.Select(error =>
                    error.Code is "DuplicateUserName" or "DuplicateEmail"
                        ? "Brugeren kunne ikke oprettes med de angivne oplysninger."
                        : error.Description).Distinct().ToArray());

            await userRepository.AddAsync(profile, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new RegistrationResult(profile.IdentityUserId, []);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Det unikke indeks i databasen beskytter også mod to samtidige oprettelser med samme e-mail.
            return RegistrationResult.Failure("Brugeren kunne ikke oprettes med de angivne oplysninger.");
        }
        // Fejler validering, databasen eller commit, ruller transaktionen begge gemninger tilbage.
    }
}
