using DelMedHjertet.Application.UserApp;
using DelMedHjertet.Domain.Entities;
using Xunit;

namespace DelMedHjertet.Test;

public class RegistrationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void DomainRejectsBlankName(string name) =>
        Assert.Throws<ArgumentException>(() => new User("id", name));

    [Theory]
    [InlineData("", "a@example.com", "long-password")]
    [InlineData("Alaa", "invalid", "long-password")]
    [InlineData("Alaa", "a@example.com", "short")]
    public async Task InvalidInputDoesNotReachPersistence(string name, string email, string password)
    {
        var fake = new RecordingRegistration();
        var result = await new UserCommandHandler(fake).HandleAsync(
            new UserCommand { Name = name, Email = email, Password = password });
        Assert.False(result.Succeeded);
        Assert.False(fake.Called);
    }

    [Fact]
    public async Task TrimsNameAndEmailButPreservesPassword()
    {
        var fake = new RecordingRegistration();
        var result = await new UserCommandHandler(fake).HandleAsync(
            new UserCommand { Name = " Alaa ", Email = " a@example.com ", Password = " password with spaces " });
        Assert.True(result.Succeeded);
        Assert.Equal("Alaa", fake.Profile!.Name);
        Assert.Equal("a@example.com", fake.Email);
        Assert.Equal(" password with spaces ", fake.Password);
        Assert.Equal(fake.Profile.IdentityUserId, result.UserId);
    }

    private sealed class RecordingRegistration : IUserRegistration
    {
        public bool Called { get; private set; }
        public User? Profile { get; private set; }
        public string? Email { get; private set; }
        public string? Password { get; private set; }
        public Task<RegistrationResult> CreateAsync(User profile, string email, string password,
            CancellationToken cancellationToken = default)
        {
            Called = true; Profile = profile; Email = email; Password = password;
            return Task.FromResult(new RegistrationResult(profile.IdentityUserId, []));
        }
    }
}
