
using Borrowly.Domain.Entities;

namespace Borrowly.Domain.Tests;

public class EquipmentImageTests
{
    [Fact]
    public void Constructor_WithValidData_CreatesImage()
    {
        var image = new EquipmentImage(
            equipmentId: 1,
            imageUrl: "https://example.com/image.jpg",
            displayOrder: 0);

        Assert.Equal(1, image.EquipmentId);
        Assert.Equal("https://example.com/image.jpg", image.ImageUrl);
        Assert.Equal(0, image.DisplayOrder);
        Assert.True(image.UploadedAt > DateTime.MinValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidEquipmentId_ThrowsException(
        int equipmentId)
    {
        Assert.Throws<ArgumentException>(
            () => new EquipmentImage(
                equipmentId,
                "https://example.com/image.jpg",
                0));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Constructor_WithEmptyImageUrl_ThrowsException(
        string imageUrl)
    {
        Assert.Throws<ArgumentException>(
            () => new EquipmentImage(1, imageUrl, 0));
    }

    [Fact]
    public void Constructor_TrimsImageUrl()
    {
        var image = new EquipmentImage(
            1,
            "  https://example.com/image.jpg  ",
            0);

        Assert.Equal(
            "https://example.com/image.jpg",
            image.ImageUrl);
    }

    [Fact]
    public void Constructor_WithImageUrlLongerThan500Characters_ThrowsException()
    {
        var imageUrl = "https://example.com/" + new string('a', 500);

        Assert.Throws<ArgumentException>(
            () => new EquipmentImage(1, imageUrl, 0));
    }

    [Fact]
    public void Constructor_WithImageUrlOf500Characters_Succeeds()
    {
        var imageUrl = "https://example.com/" + new string('a', 480);

        var image = new EquipmentImage(1, imageUrl, 0);

        Assert.Equal(imageUrl, image.ImageUrl);
        Assert.Equal(500, image.ImageUrl.Length);
    }

    [Fact]
    public void Constructor_WithNegativeDisplayOrder_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new EquipmentImage(
                1,
                "https://example.com/image.jpg",
                -1));
    }

    [Fact]
    public void Constructor_WithPositiveDisplayOrder_Succeeds()
    {
        var image = new EquipmentImage(
            1,
            "https://example.com/image.jpg",
            3);

        Assert.Equal(3, image.DisplayOrder);
    }
}
