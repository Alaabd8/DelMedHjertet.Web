using DelMedHjertet.Application.Login;
using Xunit;

namespace DelMedHjertet.Test;

public class ReturnUrlRulesTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/Account/Manage")]
    [InlineData("/gives-vaek?side=2")]
    public void KeepsPathsOnOurOwnSite(string url) => Assert.Equal(url, ReturnUrlRules.LocalOrHome(url));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://evil.com")]
    [InlineData("http://evil.com/login")]
    [InlineData("//evil.com")]
    [InlineData("/\\evil.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("Account/Manage")]
    [InlineData("/ok\r\nSet-Cookie: x=1")]
    public void SendsEverythingElseToTheFrontPage(string? url) => Assert.Equal("/", ReturnUrlRules.LocalOrHome(url));
}
