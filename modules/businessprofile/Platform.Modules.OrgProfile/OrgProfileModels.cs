using System.Text.Json;
using System.Text.Json.Nodes;
using Platform.Authentication;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.BusinessProfile;

/// <summary>Chủ sở hữu hồ sơ: tenant, pháp nhân trong cơ cấu tổ chức, hoặc Org (hồ sơ Org của App — ADR 2026-11-19 D5).</summary>
public enum BusinessProfileOwnerType
{
    Tenant = 0,
    LegalEntity = 1,
    Org = 2,
}

public sealed record BusinessProfileOwner(BusinessProfileOwnerType Type, Guid Id);

/// <summary>Phần lõi hồ sơ doanh nghiệp dùng chung mọi sản phẩm (người bán trên hóa đơn, liên hệ, ngân hàng, đại diện).</summary>
public sealed class BusinessProfileContent
{
    public string? TaxCode { get; set; }

    public string? Address { get; set; }

    public string? Phone { get; set; }

    public string? Fax { get; set; }

    public string? Email { get; set; }

    public string? Website { get; set; }

    public string? LogoUrl { get; set; }

    public string? Representative { get; set; }

    public string? RepresentativeTitle { get; set; }

    public string? BankAccount { get; set; }

    public string? BankName { get; set; }

    public string? Province { get; set; }

    public string? PaymentCode { get; set; }

    public string? LegalRepPhone { get; set; }

    public DateOnly? LegalRepDob { get; set; }

    public string? LegalRepPassport { get; set; }

    public string? IdentityCard { get; set; }

    public bool UseIdentityCard { get; set; }

    public int? LegalRepGender { get; set; }
}

/// <summary>Hồ sơ đầy đủ trả cho API/UI: lõi + các khối mở rộng theo <see cref="IBusinessProfileExtension.Key"/>.</summary>
public sealed record BusinessProfileDto(
    BusinessProfileOwner Owner,
    BusinessProfileContent Core,
    IReadOnlyDictionary<string, JsonObject> Extensions);

/// <summary>
/// Điểm mở rộng hồ sơ theo sản phẩm: mỗi extension sở hữu bảng/kho riêng, đọc-ghi theo lô.
/// Payload là JSON object; extension tự validate và map sang kho của mình.
/// </summary>
public interface IBusinessProfileExtension
{
    string Key { get; }

    Task<IReadOnlyDictionary<BusinessProfileOwner, JsonObject>> LoadAsync(
        IReadOnlyCollection<BusinessProfileOwner> owners,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        BusinessProfileOwner owner,
        JsonElement payload,
        CancellationToken cancellationToken = default);
}

/// <summary>Kho phần lõi. Host cắm EF qua module EntityFramework hoặc tự implement.</summary>
public interface IBusinessProfileStore
{
    Task<BusinessProfileContent?> GetAsync(BusinessProfileOwner owner, CancellationToken cancellationToken = default);

    Task SaveAsync(BusinessProfileOwner owner, BusinessProfileContent content, Guid tenantId, Guid? orgId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Kiểm MST đã tồn tại trong scope (tenantId, orgId), loại trừ hồ sơ <paramref name="excludeOwner"/>.</summary>
    Task<bool> ExistsTaxCodeAsync(Guid tenantId, Guid? orgId, string taxCode, BusinessProfileOwner? excludeOwner, CancellationToken cancellationToken = default);
}

/// <summary>Đọc hồ sơ cho code nghiệp vụ (người bán trên hóa đơn…) — luôn kèm extension đã đăng ký.</summary>
public interface IBusinessProfileReader
{
    Task<BusinessProfileDto> GetAsync(BusinessProfileOwner owner, CancellationToken cancellationToken = default);
}

public interface IBusinessProfileService : IBusinessProfileReader
{
    Task<BusinessProfileDto> SaveAsync(
        BusinessProfileOwner owner,
        BusinessProfileContent core,
        IReadOnlyDictionary<string, JsonElement>? extensions = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Domain service hồ sơ doanh nghiệp. Resolve ambient tenant/org, kiểm MST bắt buộc + unique,
/// kiểm trần trường, ghi lõi + extension.
/// </summary>
public sealed class BusinessProfileService(
    IBusinessProfileStore store,
    IEnumerable<IBusinessProfileExtension> extensions,
    ICurrentTenantAccessor currentTenant,
    ICurrentOrgAccessor currentOrg,
    ICurrentUser<CurrentUserInfo> currentUser) : IBusinessProfileService
{
    private readonly IReadOnlyList<IBusinessProfileExtension> _extensions = extensions.ToList();

    public async Task<BusinessProfileDto> GetAsync(BusinessProfileOwner owner, CancellationToken cancellationToken = default)
    {
        var core = await store.GetAsync(owner, cancellationToken).ConfigureAwait(false) ?? new BusinessProfileContent();
        var map = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var extension in _extensions)
        {
            var loaded = await extension.LoadAsync([owner], cancellationToken).ConfigureAwait(false);
            if (loaded.TryGetValue(owner, out var payload))
                map[extension.Key] = payload;
        }

        return new BusinessProfileDto(owner, core, map);
    }

    public async Task<BusinessProfileDto> SaveAsync(
        BusinessProfileOwner owner,
        BusinessProfileContent core,
        IReadOnlyDictionary<string, JsonElement>? extensions = null,
        CancellationToken cancellationToken = default)
    {
        // Resolve ambient tenant/org — domain layer set, store không inject.
        var tenantId = currentTenant.TenantId
            ?? throw new ForbiddenException(BusinessProfileErrorCode.WorkingTenantMissing);
        var orgId = currentOrg.OrgId;

        // Kiểm MST bắt buộc (BPF-BR-001).
        if (string.IsNullOrWhiteSpace(core.TaxCode))
            throw new BadRequestException(BusinessProfileErrorCode.TaxCodeRequired);

        // Kiểm trần trước khi ghi — lỗi 400 nêu đúng trường, không để CSDL ném lỗi độ dài (B4, ADR D5).
        foreach (var (field, maxLength, read) in BusinessProfileLimits.Fields)
        {
            var isTooLong = read(core)?.Length > maxLength;
            if (isTooLong)
                throw new BadRequestException(BusinessProfileErrorCode.FieldTooLong, new ErrorMessageArgs(field, maxLength));
        }

        // Kiểm MST unique trong (tenantId, orgId) — BPF-BR-006. Loại trừ chính hồ sơ đang upsert.
        var isDuplicate = await store.ExistsTaxCodeAsync(tenantId, orgId, core.TaxCode!, owner, cancellationToken)
            .ConfigureAwait(false);
        if (isDuplicate)
            throw new BadRequestException(BusinessProfileErrorCode.TaxCodeDuplicate);

        // Tra extension theo key TRƯỚC khi ghi lõi — key lạ trả 400 mà chưa đổi gì trong CSDL (không ghi một phần).
        var resolved = new List<(IBusinessProfileExtension Extension, JsonElement Payload)>();
        if (extensions is not null)
        {
            foreach (var (key, payload) in extensions)
            {
                var extension = _extensions.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal))
                    ?? throw new BadRequestException(BusinessProfileErrorCode.ExtensionNotRegistered, $"Extension '{key}'.");
                resolved.Add((extension, payload));
            }
        }

        var user = await currentUser.GetAsync(cancellationToken).ConfigureAwait(false);
        var userId = user?.UserId ?? Guid.Empty;

        await store.SaveAsync(owner, core, tenantId, orgId, userId, cancellationToken).ConfigureAwait(false);
        foreach (var (extension, payload) in resolved)
            await extension.SaveAsync(owner, payload, cancellationToken).ConfigureAwait(false);

        return await GetAsync(owner, cancellationToken).ConfigureAwait(false);
    }
}