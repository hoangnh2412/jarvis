using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Platform.Modules.Files.Services;
using Platform.Authentication.Realms;

namespace Platform.Modules.Files.API.Controllers;

/// <summary>Folder tree browse API (requires matching <see cref="Platform.Modules.Files.Storage.IFileTreeProvider"/> registration).</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/files")]
public sealed class FolderController(IFileManager fileManager) : AppApiControllerBase
{
    [HttpGet("tree")]
    public async Task<IActionResult> GetTreeAsync(
        [FromQuery] string? bucket,
        [FromQuery] string? rootPath,
        CancellationToken cancellationToken)
    {
        var tree = await fileManager.GetTreeAsync(bucket, rootPath, cancellationToken);
        return Ok(tree);
    }
}
