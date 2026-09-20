using DelMedHjertet.Domain.Entities;
using Xunit;

namespace DelMedHjertet.Test;

public class UserTests
{
    [Fact]
    public void ChangeNameTrimsAndSavesName()
    {
        var user = new User("id-1", "Alaa");
        user.ChangeName("  Ny Alaa ");
        Assert.Equal("Ny Alaa", user.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ChangeNameRejectsBlankAndKeepsOldName(string name)
    {
        var user = new User("id-1", "Alaa");
        Assert.Throws<ArgumentException>(() => user.ChangeName(name));
        Assert.Equal("Alaa", user.Name);
    }

    [Fact]
    public void ChangeNameRejectsTooLongName()
    {
        var user = new User("id-1", "Alaa");
        Assert.Throws<ArgumentException>(() => user.ChangeName(new string('a', User.MaxNameLength + 1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RejectsBlankIdentityUserId(string id) =>
        Assert.Throws<ArgumentException>(() => new User(id, "Alaa"));

    [Fact]
    public void RejectsTooLongIdentityUserId() =>
        Assert.Throws<ArgumentException>(() => new User(new string('x', 451), "Alaa"));

    [Fact]
    public void TrimsNameOnCreation() => Assert.Equal("Alaa", new User("id-1", "  Alaa ").Name);
}
