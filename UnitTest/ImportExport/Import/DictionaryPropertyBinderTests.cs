using Platform.Modules.ImportExport.Application.Import;

namespace UnitTest.ImportExport.Import;

public class DictionaryPropertyBinderTests
{
    private sealed class Target
    {
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public decimal? Amount { get; set; }
        public string? Secret { get; set; }
    }

    [Fact]
    public void Bind_SetsWhitelistedPropertiesOnly()
    {
        var target = new Target { Secret = "keep" };
        var row = new Dictionary<string, object?>
        {
            ["Name"] = "Ana",
            ["Age"] = "21",
            ["Amount"] = "10.5",
            ["Secret"] = "hacked",
        };
        var whitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Name", "Age", "Amount"
        };

        DictionaryPropertyBinder.Bind(target, row, whitelist);

        Assert.Equal("Ana", target.Name);
        Assert.Equal(21, target.Age);
        Assert.Equal(10.5m, target.Amount);
        Assert.Equal("keep", target.Secret);
    }

    [Fact]
    public void Bind_IgnoresMissingKeys()
    {
        var target = new Target { Name = "Old", Age = 9 };
        DictionaryPropertyBinder.Bind(
            target,
            new Dictionary<string, object?>(),
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Name", "Age" });

        Assert.Equal("Old", target.Name);
        Assert.Equal(9, target.Age);
    }
}
