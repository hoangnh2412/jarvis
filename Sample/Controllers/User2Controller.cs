using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;

namespace Sample.Controllers;

[ApiVersion(ApiVersions.Current)]
[ApiController]
[Route("api/v{version:apiVersion}/users")]
public class User2Controller : AppApiControllerBase
{
    [HttpGet]
    public IActionResult GetV2() => Ok(new
    {
        Data = "User API v2"
    });
}