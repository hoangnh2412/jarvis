namespace Platform.OrgStructure.Services;

/// <summary>Tenant + tổ chức đang làm việc của request, dùng cho API cơ cấu tổ chức.</summary>
public interface IOrgStructureWorkingScope
{
    /// <summary>Thiếu tenant hoặc tổ chức ⇒ <c>ForbiddenException</c> <see cref="OrgStructureErrorCode.WorkingScopeMissing"/>.</summary>
    Task<OrgStructureWorkingScope> RequireAsync(CancellationToken cancellationToken = default);

    /// <summary>Thiếu tenant hoặc tổ chức ⇒ <c>null</c>.</summary>
    Task<OrgStructureWorkingScope?> FindAsync(CancellationToken cancellationToken = default);
}

public readonly record struct OrgStructureWorkingScope(Guid TenantId, Guid OrgId);
