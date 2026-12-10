using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Modules.Setting.API.Models;
using Platform.Modules.Setting.Authorization;
using Platform.Modules.Setting.Services;
using Platform.Authentication.Realms;

namespace Platform.Modules.Setting.API.Controllers;

/// <summary>
/// Cấu hình riêng tổ chức (Org) — SET-UC-005, SET-BR-001 phạm vi Org.
/// Quyền bao trùm (SET-BR-016): admin tenant có <c>Tenant.Setting.*</c> cũng được truy cập Org settings
/// mà không cần <c>Org.Setting.*</c> riêng — không phân quyền riêng từng Org.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/org/settings")]
[Authorize]
[ApiController]
public sealed class OrgSettingController(ISettingManager settingManager) : AppApiControllerBase
{
    /// <summary>Danh sách nhóm cấu hình (menu / tab).</summary>
    [HttpGet("groups")]
    public IActionResult GetGroups()
    {
        if (!HasOrgSettingAccess(view: true)) return Forbid();
        return Ok(settingManager.GetGroups());
    }

    /// <summary>Metadata Library (không kèm Value runtime).</summary>
    [HttpGet("definitions")]
    public IActionResult GetDefinitions([FromQuery] string? group = null)
    {
        if (!HasOrgSettingAccess(view: true)) return Forbid();
        return Ok(settingManager.GetDefinitions(group));
    }

    /// <summary>Form UI: definitions + giá trị hiện tại hoặc kế thừa (SET-BR-015).</summary>
    [HttpGet("form")]
    public async Task<IActionResult> GetFormAsync(
        [FromQuery] string? group,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: true)) return Forbid();
        var form = await settingManager.GetFormAsync(group, cancellationToken).ConfigureAwait(false);
        return Ok(form);
    }

    /// <summary>Giá trị đã lưu DB theo group.</summary>
    [HttpGet]
    public async Task<IActionResult> GetByGroupAsync(
        [FromQuery] string? group,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: true)) return Forbid();
        var settings = await settingManager.GetByGroupAsync(group, cancellationToken).ConfigureAwait(false);
        return Ok(settings);
    }

    /// <summary>Lưu cả form group (upsert).</summary>
    [HttpPut("group/{group}")]
    public async Task<IActionResult> SaveGroupAsync(
        string group,
        [FromBody] SettingGroupSaveRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: false)) return Forbid();
        var settings = await settingManager
            .SaveGroupAsync(group, request.Values, cancellationToken)
            .ConfigureAwait(false);
        return Ok(settings);
    }

    /// <summary>Đọc một setting theo Key.</summary>
    [HttpGet("{key}")]
    public async Task<IActionResult> GetAsync(
        string key,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: true)) return Forbid();
        var setting = await settingManager.GetRequiredAsync(key, cancellationToken).ConfigureAwait(false);
        return Ok(setting);
    }

    /// <summary>Tạo một row theo Key.</summary>
    [HttpPost("{key}")]
    public async Task<IActionResult> CreateAsync(
        string key,
        [FromBody] SettingValueRequest? request,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: false)) return Forbid();
        var setting = await settingManager.CreateAsync(key, request?.Value, cancellationToken).ConfigureAwait(false);
        return Ok(setting);
    }

    /// <summary>Cập nhật Value theo Key.</summary>
    [HttpPut("{key}")]
    public async Task<IActionResult> UpdateAsync(
        string key,
        [FromBody] SettingValueRequest request,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: false)) return Forbid();
        var setting = await settingManager.UpdateAsync(key, request.Value, cancellationToken).ConfigureAwait(false);
        return Ok(setting);
    }

    /// <summary>Xóa một setting theo Key.</summary>
    [HttpDelete("{key}")]
    public async Task<IActionResult> DeleteAsync(
        string key,
        CancellationToken cancellationToken)
    {
        if (!HasOrgSettingAccess(view: false)) return Forbid();
        await settingManager.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    /// <summary>
    /// Kiểm quyền bao trùm (SET-BR-016): <c>Org.Setting.*</c> hoặc <c>Tenant.Setting.*</c>.
    /// Admin tenant không cần phân quyền riêng từng Org.
    /// </summary>
    /// <param name="view">True = chỉ cần View; False = cần Manage.</param>
    private bool HasOrgSettingAccess(bool view)
    {
        var user = HttpContext.User;
        if (view)
        {
            // View: Org.Setting.View || Tenant.Setting.View || Tenant.Setting.Manage (Manage bao trùm View)
            return user.HasClaim("Permission", OrgSettingPermissions.View)
                || user.HasClaim("Permission", TenantSettingPermissions.View)
                || user.HasClaim("Permission", TenantSettingPermissions.Manage);
        }

        // Manage: Org.Setting.Manage || Tenant.Setting.Manage
        return user.HasClaim("Permission", OrgSettingPermissions.Manage)
            || user.HasClaim("Permission", TenantSettingPermissions.Manage);
    }
}
