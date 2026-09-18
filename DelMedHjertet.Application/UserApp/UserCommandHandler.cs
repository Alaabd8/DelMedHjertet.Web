using System.ComponentModel.DataAnnotations;
using DelMedHjertet.Domain.Entities;

namespace DelMedHjertet.Application.UserApp;

public sealed class UserCommandHandler(IUserRegistration registration)
{
    public async Task<RegistrationResult> HandleAsync(UserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(command.Name) || command.Name.Trim().Length > User.MaxNameLength)
            return RegistrationResult.Failure("Navn skal være mellem 1 og 100 tegn.");
        var email = command.Email?.Trim() ?? "";
        if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email) || email.Length == 0)
            return RegistrationResult.Failure("Indtast en gyldig e-mail.");
        if (string.IsNullOrEmpty(command.Password) || command.Password.Length < 12 || command.Password.Length > 128)
            return RegistrationResult.Failure("Adgangskoden skal være mellem 12 og 128 tegn.");

        var profile = new User(Guid.NewGuid().ToString(), command.Name);
        return await registration.CreateAsync(profile, email, command.Password, cancellationToken);
    }
}
