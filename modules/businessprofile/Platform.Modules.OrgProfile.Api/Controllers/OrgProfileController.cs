using Asp.Versioning;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Services;
using Platform.Modules.BusinessProfile.Api.Models;
using Platform.Orgs.Abstractions;

namespace Platform.Modules.BusinessProfile.Api.Controllers;

/// <summary>
/// Hồ sơ của Org đang làm việc (ADR 2026-11-19 realm-scope-lock D5): chỉ xem và sửa, không có tạo.
/// Chưa lưu thì trả hồ sơ trống; lần lưu đầu tạo bản ghi. Mã, tên Org lấy từ catalog, chỉ để xem.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/app/org-profile")]
public sealed class BusinessProfileController(
    IBusinessProfileService profiles,
    IBusinessProfileWorkingOwner workingOwner,
    ICurrentTenantAccessor currentTenant,
    IOrgCatalog orgCatalog) : AppApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var owner = await workingOwner.RequireAsync(cancellationToken).ConfigureAwait(false);
        var profile = await profiles.GetAsync(owner, cancellationToken).ConfigureAwait(false);
        return Ok(await ToResponseAsync(profile, cancellationToken).ConfigureAwait(false));
    }

    [HttpPut]
    public async Task<IActionResult> Put([FromBody] BusinessProfileSaveBody body, CancellationToken cancellationToken)
    {
        var owner = await workingOwner.RequireAsync(cancellationToken).ConfigureAwait(false);
        var saved = await profiles.SaveAsync(owner, body.Core ?? new BusinessProfileContent(), body.Extensions, cancellationToken)
            .ConfigureAwait(false);
        return Ok(await ToResponseAsync(saved, cancellationToken).ConfigureAwait(false));
    }

    private async Task<BusinessProfileResponse> ToResponseAsync(BusinessProfileDto profile, CancellationToken cancellationToken)
    {
        var org = new BusinessProfileOrg(profile.Owner.Id, string.Empty, string.Empty);
        if (currentTenant.TenantId is Guid tenantId)
        {
            var descriptor = await orgCatalog.GetAsync(profile.Owner.Id, tenantId, cancellationToken).ConfigureAwait(false);
            if (descriptor is not null)
                org = new BusinessProfileOrg(descriptor.Id, descriptor.Code, descriptor.Name);
        }

        return new BusinessProfileResponse(org, profile.Core, profile.Extensions);
    }

    /// <summary>Body lưu hồ sơ — không có <c>OrgId</c>: chủ hồ sơ luôn là org của phạm vi request.</summary>
    public sealed class BusinessProfileSaveBody
    {
        public BusinessProfileContent? Core { get; set; }

        public Dictionary<string, JsonElement>? Extensions { get; set; }
    }
}
