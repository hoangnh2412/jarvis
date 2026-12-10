using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Platform.Authentication.Realms;

/// <summary>Lớp cha cho API dùng chung hai site — danh sách đóng trong test kiến trúc.</summary>
[Authorize(Policy = RealmPolicies.Any)]
public abstract class SharedApiControllerBase : ControllerBase
{
}
