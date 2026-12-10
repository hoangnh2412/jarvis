using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Platform.Authentication.Realms;

/// <summary>Lớp cha cho API của site App — chỉ phiên <c>realm=app</c> gọi được.</summary>
[Authorize(Policy = RealmPolicies.App)]
public abstract class AppApiControllerBase : ControllerBase
{
}
