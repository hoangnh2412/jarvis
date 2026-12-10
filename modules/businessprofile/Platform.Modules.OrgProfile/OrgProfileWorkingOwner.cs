using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.BusinessProfile;

/// <summary>Chủ hồ sơ của request: org đang làm việc (ADR 2026-11-19 realm-scope-lock D5).</summary>
public interface IBusinessProfileWorkingOwner
{
    /// <summary>Thiếu org ⇒ <c>ForbiddenException</c> <see cref="BusinessProfileErrorCode.WorkingOrgMissing"/>.</summary>
    Task<BusinessProfileOwner> RequireAsync(CancellationToken cancellationToken = default);
}

/// <summary>Đọc org từ phạm vi request (ambient do middleware phạm vi gán) — client không tự chọn chủ hồ sơ.</summary>
public sealed class BusinessProfileWorkingOwner(ICurrentOrgAccessor currentOrg) : IBusinessProfileWorkingOwner
{
    public Task<BusinessProfileOwner> RequireAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (currentOrg.OrgId is not Guid orgId || orgId == Guid.Empty)
            throw new ForbiddenException(BusinessProfileErrorCode.WorkingOrgMissing);

        return Task.FromResult(new BusinessProfileOwner(BusinessProfileOwnerType.Org, orgId));
    }
}
