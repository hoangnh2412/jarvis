using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.DDD.Domain.Entities;

namespace Platform.Modules.BusinessProfile.EntityFramework;

/// <summary>Bảng lõi hồ sơ doanh nghiệp. PK = Id (Guid). Khóa 1:1 theo (OwnerType, OwnerId). Host map vào schema của mình.</summary>
public sealed class BusinessProfileEntity : IEntity<Guid>, ITenantEntity, ILogCreatedEntity, ILogUpdatedEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? OrgId { get; set; }

    public BusinessProfileOwnerType OwnerType { get; set; }

    public Guid OwnerId { get; set; }

    public string TaxCode { get; set; } = string.Empty;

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

    public DateTime CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }

    public DateTime UpdatedAt { get; set; }

    public Guid UpdatedBy { get; set; }
}

/// <summary>Cửa truy cập DbContext chứa bảng org profile của host.</summary>
public interface IBusinessProfileDbContextProvider
{
    DbContext DbContext { get; }
}

public static class BusinessProfileModelBuilderExtensions
{
    public static ModelBuilder ApplyBusinessProfileModel(this ModelBuilder modelBuilder, string schema, string table = "org_profile")
    {
        modelBuilder.Entity<BusinessProfileEntity>(entity =>
        {
            entity.ToTable(table, schema);
            entity.HasKey(profile => profile.Id);
            entity.HasIndex(profile => new { profile.OwnerType, profile.OwnerId }).IsUnique();
            entity.HasIndex(profile => new { profile.TenantId, profile.OrgId, profile.TaxCode }).IsUnique();
            entity.HasIndex(profile => new { profile.TenantId, profile.OrgId });
            entity.Property(profile => profile.TaxCode).IsRequired().HasMaxLength(BusinessProfileLimits.TaxCodeMaxLength);
            // Trần lấy từ BusinessProfileLimits — một nguồn với kiểm đầu vào 98704 (không đổi schema, giá trị giữ nguyên).
            entity.Property(profile => profile.Address).HasMaxLength(BusinessProfileLimits.AddressMaxLength);
            entity.Property(profile => profile.Phone).HasMaxLength(BusinessProfileLimits.PhoneMaxLength);
            entity.Property(profile => profile.Fax).HasMaxLength(BusinessProfileLimits.FaxMaxLength);
            entity.Property(profile => profile.Email).HasMaxLength(BusinessProfileLimits.EmailMaxLength);
            entity.Property(profile => profile.Website).HasMaxLength(BusinessProfileLimits.WebsiteMaxLength);
            entity.Property(profile => profile.LogoUrl).HasMaxLength(BusinessProfileLimits.LogoUrlMaxLength);
            entity.Property(profile => profile.Representative).HasMaxLength(BusinessProfileLimits.RepresentativeMaxLength);
            entity.Property(profile => profile.RepresentativeTitle).HasMaxLength(BusinessProfileLimits.RepresentativeTitleMaxLength);
            entity.Property(profile => profile.BankAccount).HasMaxLength(BusinessProfileLimits.BankAccountMaxLength);
            entity.Property(profile => profile.BankName).HasMaxLength(BusinessProfileLimits.BankNameMaxLength);
            entity.Property(profile => profile.Province).HasMaxLength(BusinessProfileLimits.ProvinceMaxLength);
            entity.Property(profile => profile.PaymentCode).HasMaxLength(BusinessProfileLimits.PaymentCodeMaxLength);
            entity.Property(profile => profile.LegalRepPhone).HasMaxLength(BusinessProfileLimits.LegalRepPhoneMaxLength);
            entity.Property(profile => profile.LegalRepPassport).HasMaxLength(BusinessProfileLimits.LegalRepPassportMaxLength);
            entity.Property(profile => profile.IdentityCard).HasMaxLength(BusinessProfileLimits.IdentityCardMaxLength);
        });
        return modelBuilder;
    }
}