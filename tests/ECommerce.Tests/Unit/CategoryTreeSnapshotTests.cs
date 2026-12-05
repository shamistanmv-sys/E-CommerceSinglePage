using ECommerce.Application.Catalog.Categories;

namespace ECommerce.Tests.Unit;

public sealed class CategoryTreeSnapshotTests
{
    private static readonly Guid Root = Guid.NewGuid();
    private static readonly Guid Tools = Guid.NewGuid();
    private static readonly Guid Sets = Guid.NewGuid();
    private static readonly Guid Electrical = Guid.NewGuid();
    private static readonly Guid Hidden = Guid.NewGuid();
    private static readonly Guid UnderHidden = Guid.NewGuid();

    private static CategoryTreeSnapshot CreateTree() => new(
    [
        new CategoryNode(Root, null, "Xırdavat", "xirdavat", null, null, 0, true),
        new CategoryNode(Electrical, Root, "Elektrik", "elektrik", null, null, 0, true),
        new CategoryNode(Tools, Root, "Əl alətləri", "el-aletleri", null, null, 1, true),
        new CategoryNode(Sets, Tools, "Açar dəstləri", "acar-destleri", null, null, 0, true),
        new CategoryNode(Hidden, Root, "Gizli", "gizli", null, null, 2, false),
        new CategoryNode(UnderHidden, Hidden, "Gizli alt", "gizli-alt", null, null, 0, true),
    ]);

    [Fact]
    public void GetPath_returns_root_to_node()
    {
        var path = CreateTree().GetPath(Sets).Select(n => n.Slug);
        Assert.Equal(["xirdavat", "el-aletleri", "acar-destleri"], path);
    }

    [Fact]
    public void Children_are_sorted_by_sort_order()
    {
        var children = CreateTree().GetChildren(Root).Select(n => n.Id);
        Assert.Equal([Electrical, Tools, Hidden], children);
    }

    [Fact]
    public void Subtree_includes_all_descendants()
    {
        var ids = CreateTree().GetSubtreeIds(Tools, activeOnly: true);
        Assert.Equivalent(new[] { Tools, Sets }, ids);
    }

    [Fact]
    public void Inactive_category_hides_its_whole_branch()
    {
        var tree = CreateTree();

        Assert.False(tree.IsVisible(Hidden));
        Assert.False(tree.IsVisible(UnderHidden)); // active itself, but parent is inactive
        Assert.DoesNotContain(UnderHidden, tree.GetVisibleIds());
        Assert.DoesNotContain(UnderHidden, tree.GetSubtreeIds(Root, activeOnly: true));
        Assert.Contains(UnderHidden, tree.GetSubtreeIds(Root, activeOnly: false));
    }

    [Fact]
    public void IsInSubtree_detects_cycles()
    {
        var tree = CreateTree();

        Assert.True(tree.IsInSubtree(Sets, Tools));  // moving Tools under Sets would create a cycle
        Assert.True(tree.IsInSubtree(Tools, Tools)); // a category cannot be its own parent
        Assert.False(tree.IsInSubtree(Electrical, Tools));
    }

    [Fact]
    public void FindBySlug_is_case_insensitive()
    {
        Assert.Equal(Tools, CreateTree().FindBySlug("EL-ALETLERI")?.Id);
    }
}
