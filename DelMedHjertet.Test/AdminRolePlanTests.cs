using DelMedHjertet.Infrastructure.Users;
using Xunit;

namespace DelMedHjertet.Test;

// AD17: listen i konfigurationen bestemmer alt.
public class AdminRolePlanTests
{
    [Fact]
    public void FirstAdminIsAdded() // den første admin, intet "høne og æg"
    {
        var plan = AdminRolePlan.Create([], ["konto-a"]);

        Assert.Equal(["konto-a"], plan.ToAdd);
        Assert.Empty(plan.ToRemove);
    }

    [Fact]
    public void AdminNotOnListIsRemoved()
    {
        var plan = AdminRolePlan.Create(["konto-a", "konto-b"], ["konto-a"]);

        Assert.Empty(plan.ToAdd);
        Assert.Equal(["konto-b"], plan.ToRemove);
    }

    [Fact]
    public void EmptyListRemovesAllAdmins()
    {
        var plan = AdminRolePlan.Create(["konto-a", "konto-b"], []);

        Assert.Empty(plan.ToAdd);
        Assert.Equal(["konto-a", "konto-b"], plan.ToRemove);
    }

    [Fact]
    public void NothingChangesWhenListMatches()
    {
        var plan = AdminRolePlan.Create(["konto-a"], ["konto-a"]);

        Assert.Empty(plan.ToAdd);
        Assert.Empty(plan.ToRemove);
    }

    [Fact]
    public void AddsAndRemovesAtTheSameTime()
    {
        var plan = AdminRolePlan.Create(["konto-gammel"], ["konto-ny", "konto-ny"]); // dublet tæller én gang

        Assert.Equal(["konto-ny"], plan.ToAdd);
        Assert.Equal(["konto-gammel"], plan.ToRemove);
    }
}
