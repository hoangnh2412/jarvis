using Platform.OrgStructure;

namespace UnitTest.OrgStructureCatalog;

public class OrgUnitPathFilterTests
{
    [Theory]
    [InlineData("/vna/ha-noi", "/vna/ha-noi", true)]         // exact match
    [InlineData("/vna/ha-noi/phong-ve", "/vna/ha-noi", true)] // subtree child
    [InlineData("/vna/ha-noi", "/vna", true)]                 // subtree parent
    [InlineData("/vna/ha-noi-2", "/vna/ha-noi", false)]       // /ha-noi-2 must NOT match /ha-noi
    [InlineData("/vna/ha-noi", "/vna/ha-noi-2", false)]       // reverse also false
    [InlineData("/vna", "/vna/ha-noi", false)]                // parent is NOT in subtree of child
    [InlineData("/vna/ha-noi", "/other", false)]              // different tree
    public void Contains_MatchesExactAndSubtree(string path, string selected, bool expected)
    {
        Assert.Equal(expected, OrgUnitPathFilter.Contains(path, selected));
    }

    [Theory]
    [InlineData(null, "/vna")]
    [InlineData("", "/vna")]
    [InlineData("/vna", null!)]
    [InlineData("/vna", "")]
    [InlineData(null, null!)]
    public void Contains_NullOrEmpty_ReturnsFalse(string? path, string? selected)
    {
        Assert.False(OrgUnitPathFilter.Contains(path, selected!));
    }

    [Fact]
    public void InSubtree_Expression_FiltersCorrectly()
    {
        var data = new[]
        {
            new PathHolder("/vna"),
            new PathHolder("/vna/ha-noi"),
            new PathHolder("/vna/ha-noi/phong-ve"),
            new PathHolder("/vna/da-nang"),
            new PathHolder("/other"),
            new PathHolder("/vna-2"),
        };

        var filter = OrgUnitPathFilter.InSubtree<PathHolder>(x => x.Path, "/vna/ha-noi");
        var compiled = filter.Compile();
        var matched = data.Where(compiled).Select(x => x.Path).ToArray();

        Assert.Equal(new[] { "/vna/ha-noi", "/vna/ha-noi/phong-ve" }, matched);
    }

    [Fact]
    public void InSubtree_Expression_NullPath_Excluded()
    {
        var data = new[] { new PathHolder(null!) };

        var filter = OrgUnitPathFilter.InSubtree<PathHolder>(x => x.Path, "/vna");
        var compiled = filter.Compile();

        Assert.Empty(data.Where(compiled));
    }

    private sealed record PathHolder(string? Path);
}
