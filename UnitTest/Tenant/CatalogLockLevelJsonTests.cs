using Newtonsoft.Json;
using Platform.DDD.Domain.Shared.Enums;
using Platform.Tenants.Models;

namespace UnitTest.TenantCatalog;

/// <summary>ADR 2026-11-19 realm-scope-lock D4: mức khoá trên dây là chuỗi camelCase, không nhận số.</summary>
public sealed class CatalogLockLevelJsonTests
{
    [Theory]
    [InlineData(CatalogLockLevel.None, "\"none\"")]
    [InlineData(CatalogLockLevel.Write, "\"write\"")]
    [InlineData(CatalogLockLevel.ReadWrite, "\"readWrite\"")]
    public void Serializes_as_camel_case_string(CatalogLockLevel level, string json)
    {
        Assert.Equal(json, JsonConvert.SerializeObject(level));
        Assert.Equal(level, JsonConvert.DeserializeObject<CatalogLockLevel>(json));
    }

    [Fact]
    public void Lock_request_body_reads_level_and_rejects_numbers()
    {
        var body = JsonConvert.DeserializeObject<SetCatalogLockHttpRequest>("{\"level\":\"readWrite\"}");
        var missing = JsonConvert.DeserializeObject<SetCatalogLockHttpRequest>("{}");

        Assert.Equal(CatalogLockLevel.ReadWrite, body!.Level);
        Assert.Null(missing!.Level);
        Assert.Throws<JsonSerializationException>(() =>
            JsonConvert.DeserializeObject<SetCatalogLockHttpRequest>("{\"level\":2}"));
        Assert.Throws<JsonSerializationException>(() =>
            JsonConvert.DeserializeObject<SetCatalogLockHttpRequest>("{\"level\":\"locked\"}"));
    }
}
