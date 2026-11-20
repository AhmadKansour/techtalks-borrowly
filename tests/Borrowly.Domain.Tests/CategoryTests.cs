
using Borrowly.Domain.Entities;

namespace Borrowly.Domain.Tests;

public class CategoryTests
{
    [Fact]
    public void Constructor_WithValidName_CreatesCategory()
    {
        var category = new Category("Electronics");

        Assert.Equal("Electronics", category.Name);
        Assert.NotNull(category.Equipments);
        Assert.Empty(category.Equipments);
    }

    [Fact]
    public void Constructor_TrimsName()
    {
        var category = new Category("  Electronics  ");

        Assert.Equal("Electronics", category.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Constructor_WithEmptyName_ThrowsException(string name)
    {
        Assert.Throws<ArgumentException>(
            () => new Category(name));
    }

    [Fact]
    public void Constructor_WithNameLongerThan60Characters_ThrowsException()
    {
        var name = new string('A', 61);

        Assert.Throws<ArgumentException>(
            () => new Category(name));
    }

    [Fact]
    public void Constructor_WithNameOf60Characters_Succeeds()
    {
        var name = new string('A', 60);

        var category = new Category(name);

        Assert.Equal(name, category.Name);
    }

    [Fact]
    public void UpdateName_WithValidName_UpdatesCategory()
    {
        var category = new Category("Electronics");

        category.UpdateName("Books");

        Assert.Equal("Books", category.Name);
    }

    [Fact]
    public void UpdateName_WithInvalidName_ThrowsException()
    {
        var category = new Category("Electronics");

        Assert.Throws<ArgumentException>(
            () => category.UpdateName(" "));

        Assert.Equal("Electronics", category.Name);
    }

    [Fact]
    public void UpdateName_TrimsName()
    {
        var category = new Category("Electronics");

        category.UpdateName("  Books  ");

        Assert.Equal("Books", category.Name);
    }
}
