using Platform.DDD.Domain.Entities;

namespace Platform.OrgStructure;

/// <summary>Thành viên: user trên đơn vị + vị trí công việc + cấp chuyên môn + chức vụ (tùy chọn).</summary>
public interface IOrgUnitMemberEntity : IEntity<Guid>
{
    Guid OrgId { get; set; }

    Guid OrganizationalUnitId { get; set; }

    Guid UserId { get; set; }

    Guid JobPositionId { get; set; }

    Guid JobGradeId { get; set; }

    Guid? JobTitleId { get; set; }

    bool IsActive { get; set; }
}

/// <summary>Pháp nhân kèm hồ sơ mở rộng dạng JSON (cùng shape form thông tin doanh nghiệp).</summary>
public interface ILegalEntityProfileEntity : ILegalEntityEntity
{
    string? DetailsJson { get; set; }
}