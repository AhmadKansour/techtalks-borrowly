
namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents an equipment category.
/// </summary>
public class Category
{
    public int CategoryId { get; private set; }

    public string Name { get; private set; } = null!;

    public ICollection<Equipment> Equipments { get; private set; }
        = new List<Equipment>();

    // Required by EF Core
    protected Category()
    {
    }

    public Category(string name)
    {
        SetName(name);
    }

    /// <summary>
    /// Updates the category name after validation.
    /// </summary>
    public void UpdateName(string name)
    {
        SetName(name);
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException(
                "Category name is required.",
                nameof(name));

        name = name.Trim();

        if (name.Length > 60)
            throw new ArgumentException(
                "Category name cannot exceed 60 characters.",
                nameof(name));

        Name = name;
    }
}
