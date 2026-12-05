using ECommerce.Domain.Common;

namespace ECommerce.Domain.Catalog;

/// <summary>
/// Product category. Categories form a tree through a self-referencing <see cref="ParentId"/>
/// (adjacency list), so the hierarchy depth is not limited.
/// </summary>
public sealed class Category : AuditableEntity
{
    public const int NameMaxLength = 150;
    public const int SlugMaxLength = 180;
    public const int DescriptionMaxLength = 2000;

    private readonly List<Category> _children = [];
    private readonly List<Product> _products = [];

    private Category()
    {
    }

    public Category(string name, string slug, Guid? parentId, string? description, int sortOrder, bool isActive)
    {
        Update(name, slug, parentId, description, sortOrder, isActive);
    }

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? ImageKey { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; }

    public Guid? ParentId { get; private set; }
    public Category? Parent { get; private set; }

    public IReadOnlyCollection<Category> Children => _children;
    public IReadOnlyCollection<Product> Products => _products;

    public void Update(string name, string slug, Guid? parentId, string? description, int sortOrder, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Category name is required.", nameof(Name));
        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainException("Category slug is required.", nameof(Slug));
        if (parentId.HasValue && parentId.Value == Id)
            throw new DomainException("A category cannot be its own parent.", nameof(ParentId));

        Name = name.Trim();
        Slug = slug;
        ParentId = parentId;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        SortOrder = sortOrder;
        IsActive = isActive;
    }

    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;

    public void SetImage(string? imageKey) => ImageKey = imageKey;
}
