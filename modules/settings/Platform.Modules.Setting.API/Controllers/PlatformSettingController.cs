using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Platform.Modules.Setting.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Modules.Setting.API.Models;
using Platform.Modules.Setting.Services;
using Platform.Authentication.Realms;

namespace Platform.Modules.Setting.API.Controllers;

/// <summary>
/// Cấu hình chung của site Platform (ADR 2026-11-19 realm-scope-lock D6) — cùng hợp đồng với <see cref="SettingController"/>.
/// Với phiên Platform, <c>ISettingManager</c> làm việc trên phạm vi <c>PlatformSettingScope</c>, không thuộc tenant nào.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/platform/settings")]
[Authorize(Policy = PlatformSettingPermissions.View)]
[ApiController]
public sealed class PlatformSettingController(ISettingManager settingManager) : PlatformApiControllerBase
{
    /// <summary>Danh sách nhóm cấu hình (menu / tab).</summary>
    [HttpGet("groups")]
    public IActionResult GetGroups() => Ok(settingManager.GetGroups());

    /// <summary>Metadata Library (không kèm Value runtime).</summary>
    [HttpGet("definitions")]
    public IActionResult GetDefinitions([FromQuery] string? group = null) =>
        Ok(settingManager.GetDefinitions(group));

    /// <summary>
    /// Một call cho UI: definitions của group ⊕ giá trị hiện tại (hoặc default).
    /// </summary>
    [HttpGet("form")]
    public async Task<IActionResult> GetFormAsync(
        [FromQuery] string? group,
        CancellationToken cancellationToken)
    {
        var form = await settingManager.GetFormAsync(group, cancellationToken).ConfigureAwait(false);
        return Ok(form);
    }

    /// <summary>Giá trị đã lưu DB theo group (có thể rỗng nếu chưa persist).</summary>
    [HttpGet]
    public async Task<IActionResult> GetByGroupAsync(
        [FromQuery] string? group,
        CancellationToken cancellationToken)
    {
        var settings = await settingManager.GetByGroupAsync(group, cancellationToken).ConfigureAwait(false);
        return Ok(settings);
    }

    /// <summary>Lưu cả form group trong một request (upsert tất cả key).</summary>
    [HttpPut("group/{group}")]
    [Authorize(Policy = PlatformSettingPermissions.Manage)]
    public async Task<IActionResult> SaveGroupAsync(
        string group,
        [FromBody] SettingGroupSaveRequest request,
        CancellationToken cancellationToken)
    {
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
        var setting = await settingManager.GetRequiredAsync(key, cancellationToken).ConfigureAwait(false);
        return Ok(setting);
    }

    /// <summary>Tạo một row theo Key.</summary>
    [HttpPost("{key}")]
    [Authorize(Policy = PlatformSettingPermissions.Manage)]
    public async Task<IActionResult> CreateAsync(
        string key,
        [FromBody] SettingValueRequest? request,
        CancellationToken cancellationToken)
    {
        var setting = await settingManager.CreateAsync(key, request?.Value, cancellationToken).ConfigureAwait(false);
        return Ok(setting);
    }

    /// <summary>Cập nhật Value theo Key.</summary>
    [HttpPut("{key}")]
    [Authorize(Policy = PlatformSettingPermissions.Manage)]
    public async Task<IActionResult> UpdateAsync(
        string key,
        [FromBody] SettingValueRequest request,
        CancellationToken cancellationToken)
    {
        var setting = await settingManager.UpdateAsync(key, request.Value, cancellationToken).ConfigureAwait(false);
        return Ok(setting);
    }

    /// <summary>Xóa một setting theo Key.</summary>
    [HttpDelete("{key}")]
    [Authorize(Policy = PlatformSettingPermissions.Manage)]
    public async Task<IActionResult> DeleteAsync(
        string key,
        CancellationToken cancellationToken)
    {
        await settingManager.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
