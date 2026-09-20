using DelMedHjertet.Application.UserApp;
using Xunit;

namespace DelMedHjertet.Test;

public class PasswordRulesTests
{
    [Theory]
    [InlineData("Abcdefg1")]
    [InlineData(" Password 1 ")]
    public void AcceptsValidPasswords(string password) => Assert.True(PasswordRules.IsValid(password));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Abcde1")]
    [InlineData("abcdefg1")]
    [InlineData("ABCDEFG1")]
    [InlineData("Abcdefgh")]
    public void RejectsInvalidPasswords(string? password) => Assert.False(PasswordRules.IsValid(password));

    [Fact]
    public void RejectsTooLongPassword() => Assert.False(PasswordRules.IsValid("Aa1" + new string('x', PasswordRules.MaxLength)));
}
