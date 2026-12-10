using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Platform.Authentication.Realms;

/// <summary>Lớp cha cho API của site Platform (route dưới <c>/platform/</c>) — chỉ phiên <c>realm=platform</c> gọi được.</summary>
[Authorize(Policy = RealmPolicies.Platform)]
public abstract class PlatformApiControllerBase : ControllerBase
{
}
