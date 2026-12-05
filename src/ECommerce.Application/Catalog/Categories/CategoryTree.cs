using ECommerce.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ECommerce.Application.Catalog.Categories;

public sealed record CategoryNode(
    Guid Id,
    Guid? ParentId,
    string Name,
    string Slug,
    string? Description,
    string? ImageKey,
    int SortOrder,
    bool IsActive);

/// <summary>
/// Immutable in-memory snapshot of the whole category tree. Categories are few (hundreds at most),
/// so loading them in one query and walking the tree in memory is simpler and faster than recursive SQL.
/// </summary>
public sealed class CategoryTreeSnapshot
{
    private readonly Dictionary<Guid, CategoryNode> _byId;
    private readonly Dictionary<string, CategoryNode> _bySlug;
    private readonly Dictionary<Guid, List<CategoryNode>> _children;
    private readonly List<CategoryNode> _roots;

    public CategoryTreeSnapshot(IEnumerable<CategoryNode> nodes)
    {
        var all = nodes.ToList();
        _byId = all.ToDictionary(n => n.Id);
        _bySlug = all.ToDictionary(n => n.Slug, StringComparer.OrdinalIgnoreCase);

        static List<CategoryNode> Sort(IEnumerable<CategoryNode> items) =>
            items.OrderBy(n => n.SortOrder).ThenBy(n => n.Name, StringComparer.CurrentCulture).ToList();

        _roots = Sort(all.Where(n => n.ParentId is null || !_byId.ContainsKey(n.ParentId.Value)));
        _children = all
            .Where(n => n.ParentId.HasValue)
            .GroupBy(n => n.ParentId!.Value)
            .ToDictionary(g => g.Key, g => Sort(g));
    }

    public IReadOnlyCollection<CategoryNode> All => _byId.Values;

    public IReadOnlyList<CategoryNode> Roots => _roots;

    public CategoryNode? Find(Guid id) => _byId.GetValueOrDefault(id);

    public CategoryNode? FindBySlug(string slug) => _bySlug.GetValueOrDefault(slug);

    public IReadOnlyList<CategoryNode> GetChildren(Guid parentId) =>
        _children.TryGetValue(parentId, out var list) ? list : [];

    /// <summary>Returns the path from the root category down to (and including) the given category.</summary>
    public IReadOnlyList<CategoryNode> GetPath(Guid id)
    {
        var path = new List<CategoryNode>();
        var visited = new HashSet<Guid>();
        var current = Find(id);
        while (current is not null && visited.Add(current.Id))
        {
            path.Add(current);
            current = current.ParentId.HasValue ? Find(current.ParentId.Value) : null;
        }

        path.Reverse();
        return path;
    }

    /// <summary>A category is publicly visible only when it and all of its ancestors are active.</summary>
    public bool IsVisible(Guid id)
    {
        var path = GetPath(id);
        return path.Count > 0 && path.All(n => n.IsActive);
    }

    /// <summary>The category itself plus all descendants (optionally only active branches).</summary>
    public IReadOnlyList<Guid> GetSubtreeIds(Guid id, bool activeOnly)
    {
        var result = new List<Guid>();
        var start = Find(id);
        if (start is null || (activeOnly && !start.IsActive))
            return result;

        var stack = new Stack<CategoryNode>();
        stack.Push(start);
        var visited = new HashSet<Guid>();
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (!visited.Add(node.Id))
                continue;

            result.Add(node.Id);
            foreach (var child in GetChildren(node.Id))
            {
                if (!activeOnly || child.IsActive)
                    stack.Push(child);
            }
        }

        return result;
    }

    /// <summary>True when <paramref name="candidateId"/> is <paramref name="ancestorId"/> or lies below it.</summary>
    public bool IsInSubtree(Guid candidateId, Guid ancestorId) =>
        GetPath(candidateId).Any(n => n.Id == ancestorId);

    /// <summary>IDs of all categories that are visible on the public website.</summary>
    public IReadOnlyList<Guid> GetVisibleIds() =>
        _roots.Where(r => r.IsActive).SelectMany(r => GetSubtreeIds(r.Id, activeOnly: true)).ToList();
}

public interface ICategoryTreeProvider
{
    Task<CategoryTreeSnapshot> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Must be called after any category change.</summary>
    void Invalidate();
}

internal sealed class CategoryTreeProvider(IApplicationDbContext db, IMemoryCache cache) : ICategoryTreeProvider
{
    private const string CacheKey = "catalog:category-tree";

    public async Task<CategoryTreeSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out CategoryTreeSnapshot? cached) && cached is not null)
            return cached;

        var nodes = await db.Categories
            .AsNoTracking()
            .Select(c => new CategoryNode(c.Id, c.ParentId, c.Name, c.Slug, c.Description, c.ImageKey, c.SortOrder, c.IsActive))
            .ToListAsync(cancellationToken);

        var snapshot = new CategoryTreeSnapshot(nodes);
        cache.Set(CacheKey, snapshot, TimeSpan.FromMinutes(10));
        return snapshot;
    }

    public void Invalidate() => cache.Remove(CacheKey);
}
