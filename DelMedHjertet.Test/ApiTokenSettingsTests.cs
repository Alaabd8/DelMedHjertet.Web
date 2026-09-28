using DelMedHjertet.Infrastructure.ApiTokens;
using Xunit;

namespace DelMedHjertet.Test;

public class ApiTokenSettingsTests
{
    [Fact]
    public void TokenLivesFiveMinutes() => Assert.Equal(TimeSpan.FromMinutes(5), ApiTokenSettings.Lifetime);

    [Fact]
    public void IssuerAndAudienceAreDifferent() =>
        Assert.NotEqual(ApiTokenSettings.Issuer, ApiTokenSettings.Audience);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingKeyStopsTheApp(string? key) =>
        Assert.Throws<InvalidOperationException>(() => ApiTokenSettings.SigningKeyBytes(key));

    [Fact]
    public void KeyThatIsNotBase64StopsTheApp() =>
        Assert.Throws<InvalidOperationException>(() => ApiTokenSettings.SigningKeyBytes("ikke base64!"));

    [Fact]
    public void KeyShorterThan32BytesStopsTheApp() =>
        Assert.Throws<InvalidOperationException>(() =>
            ApiTokenSettings.SigningKeyBytes(Convert.ToBase64String(new byte[31])));

    [Fact]
    public void KeyOf32BytesIsAccepted() =>
        Assert.Equal(32, ApiTokenSettings.SigningKeyBytes(Convert.ToBase64String(new byte[32])).Length);
}
