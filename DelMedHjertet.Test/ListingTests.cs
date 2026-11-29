using DelMedHjertet.Domain.Listings;
using Xunit;

namespace DelMedHjertet.Test;

public class ListingTests
{
    private static readonly DateTime Now = new(2026, 9, 28, 10, 0, 0, DateTimeKind.Utc);

    private static Listing Create(
        int ownerId = 1,
        ListingType type = ListingType.Offer,
        string title = "Sofa",
        string? description = "Grå sofa, god stand",
        ListingCategory category = ListingCategory.Furniture,
        string city = "Odense",
        DateTime? createdAtUtc = null) =>
        new(ownerId, type, title, description, category, city, createdAtUtc ?? Now);

    [Theory]
    [InlineData(ListingType.Offer)]
    [InlineData(ListingType.Wanted)]
    public void KeepsTheType(ListingType type) => Assert.Equal(type, Create(type: type).Type);

    [Theory]
    [InlineData(0)]  // ikke sat
    [InlineData(99)] // fx sendt med Postman
    public void RejectsUnknownType(int type) =>
        Assert.Throws<ArgumentException>(() => Create(type: (ListingType)type));

    [Fact]
    public void TypeCannotBeChangedFromOutside() =>
        // F3: ingen offentlig setter. Kun konstruktøren (og EF Core) kan sætte typen.
        Assert.False(typeof(Listing).GetProperty(nameof(Listing.Type))!.SetMethod!.IsPublic);

    [Fact]
    public void NewListingIsActiveWithOwnerAndTime()
    {
        var listing = Create(ownerId: 7);

        Assert.Equal(7, listing.OwnerId);
        Assert.Equal(ListingStatus.Active, listing.Status);
        Assert.Equal(Now, listing.CreatedAtUtc);
        Assert.Equal(ListingCategory.Furniture, listing.Category);
    }

    [Fact]
    public void TrimsTitleDescriptionAndCity()
    {
        var listing = Create(title: "  Sofa ", description: "  Grå sofa, god stand ", city: " Odense  ");

        Assert.Equal("Sofa", listing.Title);
        Assert.Equal("Grå sofa, god stand", listing.Description);
        Assert.Equal("Odense", listing.City);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RejectsInvalidOwner(int ownerId) =>
        Assert.Throws<ArgumentException>(() => Create(ownerId: ownerId));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    [InlineData("  ab  ")] // mellemrum tæller ikke med
    public void RejectsTooShortTitle(string title) =>
        Assert.Throws<ArgumentException>(() => Create(title: title));

    [Fact]
    public void RejectsTooLongTitle() =>
        Assert.Throws<ArgumentException>(() => Create(title: new string('a', Listing.MaxTitleLength + 1)));

    [Fact]
    public void AcceptsTitleAtBothLimits()
    {
        Assert.Equal(Listing.MinTitleLength, Create(title: "abc").Title.Length);
        Assert.Equal(Listing.MaxTitleLength, Create(title: new string('a', Listing.MaxTitleLength)).Title.Length);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DescriptionIsOptionalAndStoredAsEmptyText(string? description) =>
        Assert.Equal("", Create(description: description).Description);

    [Fact]
    public void RejectsTooLongDescription() =>
        Assert.Throws<ArgumentException>(() =>
            Create(description: new string('a', Listing.MaxDescriptionLength + 1)));

    [Fact]
    public void AcceptsDescriptionAtMaxLength() =>
        Assert.Equal(2000, Create(description: new string('a', Listing.MaxDescriptionLength)).Description.Length);

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    public void RejectsTooShortCity(string city) =>
        Assert.Throws<ArgumentException>(() => Create(city: city));

    [Fact]
    public void RejectsTooLongCity() =>
        Assert.Throws<ArgumentException>(() => Create(city: new string('a', Listing.MaxCityLength + 1)));

    [Theory]
    [InlineData(0)]  // ikke valgt
    [InlineData(99)] // fx sendt med Postman
    public void RejectsUnknownCategory(int category) =>
        Assert.Throws<ArgumentException>(() => Create(category: (ListingCategory)category));

    [Fact]
    public void RejectsTimeThatIsNotUtc() =>
        Assert.Throws<ArgumentException>(() => Create(createdAtUtc: new DateTime(2026, 9, 28, 10, 0, 0)));

    [Fact]
    public void ScriptTextIsKeptAsPlainText()
    {
        // Domain gemmer teksten uændret. Web skal vise den som tekst (A11).
        var listing = Create(description: "<script>alert(1)</script>");
        Assert.Equal("<script>alert(1)</script>", listing.Description);
    }

    [Fact]
    public void RemoveSetsStatusRemoved() // AD7
    {
        var listing = Create();

        listing.Remove();

        Assert.Equal(ListingStatus.Removed, listing.Status);
    }

    [Fact]
    public void CannotRemoveTwice()
    {
        var listing = Create();
        listing.Remove();

        Assert.Throws<InvalidOperationException>(listing.Remove);
        Assert.Equal(ListingStatus.Removed, listing.Status);
    }

    [Fact]
    public void EditChangesTheFourFieldsAndTrims() // RS4, RS6
    {
        var listing = Create();

        listing.Edit("  Lænestol ", "  Brun, lidt slidt ", ListingCategory.Other, " Vejle ");

        Assert.Equal("Lænestol", listing.Title);
        Assert.Equal("Brun, lidt slidt", listing.Description);
        Assert.Equal(ListingCategory.Other, listing.Category);
        Assert.Equal("Vejle", listing.City);
    }

    [Fact]
    public void EditKeepsOwnerTypeStatusAndTime() // RS3, RS6
    {
        var listing = Create(ownerId: 7, type: ListingType.Wanted);

        listing.Edit("Lænestol", null, ListingCategory.Other, "Vejle");

        Assert.Equal(7, listing.OwnerId);
        Assert.Equal(ListingType.Wanted, listing.Type);
        Assert.Equal(ListingStatus.Active, listing.Status);
        Assert.Equal(Now, listing.CreatedAtUtc);
    }

    [Theory]
    [InlineData("ab", "Odense", 1)]   // for kort titel
    [InlineData("Sofa", "A", 1)]      // for kort by
    [InlineData("Sofa", "Odense", 0)] // kategori ikke valgt
    [InlineData("Sofa", "Odense", 99)] // ukendt kategori, fx sendt med Postman
    public void EditRejectsInvalidValuesAndChangesNothing(string title, string city, int category)
    {
        var listing = Create();

        Assert.Throws<ArgumentException>(() =>
            listing.Edit(title, "Ny beskrivelse", (ListingCategory)category, city));

        // Intet er ændret, heller ikke de felter, der var gyldige.
        Assert.Equal("Sofa", listing.Title);
        Assert.Equal("Grå sofa, god stand", listing.Description);
        Assert.Equal(ListingCategory.Furniture, listing.Category);
        Assert.Equal("Odense", listing.City);
    }

    [Fact]
    public void EditRejectsTooLongDescription() =>
        Assert.Throws<ArgumentException>(() =>
            Create().Edit("Sofa", new string('a', Listing.MaxDescriptionLength + 1), ListingCategory.Furniture,
                "Odense"));

    [Fact]
    public void CannotEditRemovedListing() // RS9
    {
        var listing = Create();
        listing.Remove();

        Assert.Throws<InvalidOperationException>(() =>
            listing.Edit("Lænestol", null, ListingCategory.Other, "Vejle"));
        Assert.Equal("Sofa", listing.Title);
    }

    [Fact]
    public void StatusCannotBeChangedFromOutside() =>
        // Kun konstruktøren og Remove() kan sætte status, så "Fjernet" ikke kan omgås.
        Assert.False(typeof(Listing).GetProperty(nameof(Listing.Status))!.SetMethod!.IsPublic);
}
