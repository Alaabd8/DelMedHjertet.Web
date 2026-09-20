using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Domain.Entities;
using Xunit;

namespace DelMedHjertet.Test;

public class UserCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_ThrowsWhenCommandIsNull()
    {
        var handler = new UserCommandHandler(new FakeUserRegistration());

        await Assert.ThrowsAsync<ArgumentNullException>(() => handler.HandleAsync(null!));
    }

    [Theory]
    [InlineData("", "a@example.com", "Test-password-123!", "Navn skal være mellem 1 og 100 tegn.")]
    [InlineData("   ", "a@example.com", "Test-password-123!", "Navn skal være mellem 1 og 100 tegn.")]
    [InlineData("Alaa", "", "Test-password-123!", "Indtast en gyldig e-mail.")]
    [InlineData("Alaa", "not-an-email", "Test-password-123!", "Indtast en gyldig e-mail.")]
    [InlineData("Alaa", "a@example.com", "short", "Adgangskoden skal være mellem 8 og 128 tegn og indeholde mindst ét stort bogstav, ét lille bogstav og ét tal.")]
    public async Task HandleAsync_RejectsInvalidInput(
        string name,
        string email,
        string password,
        string expectedError)
    {
        var registration = new FakeUserRegistration();
        var handler = new UserCommandHandler(registration);

        var result = await handler.HandleAsync(new UserCommand
        {
            Name = name,
            Email = email,
            Password = password
        });

        Assert.False(result.Succeeded);
        Assert.Equal([expectedError], result.Errors);
        Assert.False(registration.WasCalled);
    }

    [Fact]
    public async Task HandleAsync_TrimmsEmailAndDelegatesToRegistration()
    {
        var registration = new FakeUserRegistration();
        var handler = new UserCommandHandler(registration);
        var command = new UserCommand
        {
            Name = "  Alaa  ",
            Email = "  a@example.com  ",
            Password = "Test-password-123!"
        };

        var result = await handler.HandleAsync(command);

        Assert.True(result.Succeeded);
        Assert.Equal(registration.Result, result);
        Assert.True(registration.WasCalled);
        Assert.NotNull(registration.Profile);
        Assert.Equal("Alaa", registration.Profile!.Name);
        Assert.Equal("a@example.com", registration.Email);
        Assert.Equal(command.Password, registration.Password);
        Assert.Equal(command.Password, registration.CapturedPassword);
    }

    private class FakeUserRegistration : IUserRegistration
    {
        public bool WasCalled { get; private set; }
        public User? Profile { get; private set; }
        public string? Email { get; private set; }
        public string? Password { get; private set; }
        public string? CapturedPassword { get; private set; }
        public CancellationToken CapturedCancellationToken { get; private set; }
        public RegistrationResult Result { get; private set; } = new("user-1", []);

        public Task<RegistrationResult> CreateAsync(User profile, string email, string password,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            Profile = profile;
            Email = email;
            Password = password;
            CapturedPassword = password;
            CapturedCancellationToken = cancellationToken;
            Result = new RegistrationResult(profile.IdentityUserId, []);
            return Task.FromResult(Result);
        }
    }
}
