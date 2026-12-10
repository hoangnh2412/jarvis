using Asp.Versioning;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.BusinessProfile.Api.Models;

namespace Platform.Modules.BusinessProfile.Api.Controllers;

/// <summary>
/// Hồ sơ của Tenant đang làm việc: chỉ xem và sửa, không có tạo.
/// Chưa lưu thì trả hồ sơ trống; lần lưu đầu tạo bản ghi. Chủ sở hữu = tenant (không phải org).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/app/tenant-profile")]
public sealed class TenantProfileController(
    IBusinessProfileService profiles,
    ICurrentTenantAccessor currentTenant) : AppApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var owner = RequireOwner();
        var profile = await profiles.GetAsync(owner, cancellationToken).ConfigureAwait(false);
        return Ok(ToResponse(profile));
    }

    [HttpPut]
    public async Task<IActionResult> Put([FromBody] TenantProfileSaveBody body, CancellationToken cancellationToken)
    {
        var owner = RequireOwner();
        var saved = await profiles.SaveAsync(owner, body.Core ?? new BusinessProfileContent(), body.Extensions, cancellationToken)
            .ConfigureAwait(false);
        return Ok(ToResponse(saved));
    }

    private BusinessProfileOwner RequireOwner()
    {
        if (currentTenant.TenantId is not Guid tenantId || tenantId == Guid.Empty)
            throw new ForbiddenException(BusinessProfileErrorCode.WorkingTenantMissing);

        return new BusinessProfileOwner(BusinessProfileOwnerType.Tenant, tenantId);
    }

    private static TenantProfileResponse ToResponse(BusinessProfileDto profile) =>
        new(profile.Core, profile.Extensions);

    /// <summary>Body lưu hồ sơ — chủ hồ sơ luôn là tenant của phạm vi request.</summary>
    public sealed class TenantProfileSaveBody
    {
        public BusinessProfileContent? Core { get; set; }

        public Dictionary<string, JsonElement>? Extensions { get; set; }
    }
}
