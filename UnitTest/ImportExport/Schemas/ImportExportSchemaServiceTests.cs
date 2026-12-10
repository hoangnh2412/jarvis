using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Platform.Modules.ImportExport.Application.Schemas;
using Platform.Modules.ImportExport.Domain.Exceptions;

namespace UnitTest.ImportExport.Schemas;

public class ImportExportSchemaServiceTests
{
    private sealed class TestImportRow
    {
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
    }

    private static ImportExportSchemaService CreateSut(
        Action<ImportExportEntityRegistryOptions>? configureEntities = null,
        Action<ImportExportFieldCatalogOptions>? configureFields = null)
    {
        configureEntities ??= o => o.Add<TestImportRow>("Test", "Test Entity");
        configureFields ??= o => o.AddFields(
            "Test",
            ImportExportFieldSchemas.String("Name", required: true, maxLength: 100),
            ImportExportFieldSchemas.Int("Age", min: 1, max: 99));

        var registry = new ImportExportEntityRegistry(Options.Create(BuildEntities(configureEntities)));
        var fieldSource = new OptionsImportExportFieldSource(Options.Create(BuildFields(configureFields)));
        return new ImportExportSchemaService(
            registry,
            fieldSource,
            NullLogger<ImportExportSchemaService>.Instance);
    }

    private static ImportExportEntityRegistryOptions BuildEntities(
        Action<ImportExportEntityRegistryOptions> configure)
    {
        var options = new ImportExportEntityRegistryOptions();
        configure(options);
        return options;
    }

    private static ImportExportFieldCatalogOptions BuildFields(
        Action<ImportExportFieldCatalogOptions> configure)
    {
        var options = new ImportExportFieldCatalogOptions();
        configure(options);
        return options;
    }

    [Fact]
    public void ListEntities_ReturnsRegisteredSummary()
    {
        var sut = CreateSut();
        var list = sut.ListEntities();

        Assert.Single(list);
        Assert.Equal("Test", list[0].Key);
        Assert.Equal("Test Entity", list[0].DisplayName);
    }

    [Fact]
    public void GetFields_ReturnsCatalogFields()
    {
        var sut = CreateSut();
        var fields = sut.GetFields("Test");

        Assert.Equal(2, fields.Count);
    }

    [Fact]
    public void GetFields_MapsValidationMetadata()
    {
        var sut = CreateSut();
        var name = sut.GetFields("Test").Single(f => f.Name == "Name");
        var age = sut.GetFields("Test").Single(f => f.Name == "Age");

        Assert.True(name.Required);
        Assert.Equal(100, name.MaxLength);
        Assert.Equal(1, age.Min);
        Assert.Equal(99, age.Max);
        Assert.Equal("string", name.DataType);
        Assert.True(age.IsNumeric);
    }

    [Fact]
    public void GetFields_ResolvesDottedLegacyKey()
    {
        var sut = CreateSut(
            options => options.Add<TestImportRow>("Acc.BankVoucher", "Phiếu thu/chi tiền gửi"),
            fields => fields.AddFields(
                "Acc.BankVoucher",
                ImportExportFieldSchemas.String("Direction", required: true),
                ImportExportFieldSchemas.Decimal("Amount", required: true)));

        Assert.Equal(2, sut.GetFields("Acc.BankVoucher").Count);
    }

    [Fact]
    public void GetFields_UnknownKey_ThrowsNotFound()
    {
        var sut = CreateSut();
        Assert.Throws<ImportExportEntityNotFoundException>(() => sut.GetFields("Missing"));
    }

    [Fact]
    public void GetFields_EmptyCatalog_ThrowsNotConfigured()
    {
        var sut = CreateSut(
            o => o.Add<TestImportRow>("Empty", "Empty Entity"),
            _ => { });

        Assert.Throws<ImportExportFieldsNotConfiguredException>(() => sut.GetFields("Empty"));
    }
}
