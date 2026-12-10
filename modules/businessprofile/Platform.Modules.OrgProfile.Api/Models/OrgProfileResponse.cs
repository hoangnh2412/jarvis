using System.Text.Json.Nodes;

namespace Platform.Modules.BusinessProfile.Api.Models;

/// <summary>Mã, tên Org chỉ để xem — đổi ở site Platform.</summary>
public sealed record BusinessProfileOrg(Guid Id, string Code, string Name);

public sealed record BusinessProfileResponse(
    BusinessProfileOrg Org,
    BusinessProfileContent Core,
    IReadOnlyDictionary<string, JsonObject> Extensions);
