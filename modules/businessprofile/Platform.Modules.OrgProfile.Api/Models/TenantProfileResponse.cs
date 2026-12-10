using System.Text.Json.Nodes;

namespace Platform.Modules.BusinessProfile.Api.Models;

/// <summary>Hồ sơ tenant — không có thông tin Org (tenant là chủ sở hữu trực tiếp).</summary>
public sealed record TenantProfileResponse(
    BusinessProfileContent Core,
    IReadOnlyDictionary<string, JsonObject> Extensions);
