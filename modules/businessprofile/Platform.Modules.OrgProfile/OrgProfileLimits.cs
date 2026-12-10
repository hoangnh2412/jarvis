namespace Platform.Modules.BusinessProfile;

/// <summary>
/// Trần độ dài phần lõi hồ sơ — một nguồn cho kiểm đầu vào (400 <see cref="BusinessProfileErrorCode.FieldTooLong"/>)
/// và cột EF (<c>HasMaxLength</c>). Frontend đặt <c>maxLength</c> theo bảng này.
/// </summary>
public static class BusinessProfileLimits
{
    public const int TaxCodeMaxLength = 20;

    public const int AddressMaxLength = 1000;

    public const int PhoneMaxLength = 30;

    public const int FaxMaxLength = 30;

    public const int EmailMaxLength = 320;

    public const int WebsiteMaxLength = 1000;

    public const int LogoUrlMaxLength = 1000;

    public const int RepresentativeMaxLength = 400;

    public const int RepresentativeTitleMaxLength = 400;

    public const int BankAccountMaxLength = 50;

    public const int BankNameMaxLength = 400;

    public const int ProvinceMaxLength = 400;

    public const int PaymentCodeMaxLength = 50;

    public const int LegalRepPhoneMaxLength = 30;

    public const int LegalRepPassportMaxLength = 50;

    public const int IdentityCardMaxLength = 50;

    /// <summary>Tên trường (camelCase như trên dây) → trần. Dùng để kiểm một lượt và báo đúng trường vượt.</summary>
    public static IReadOnlyList<(string Field, int MaxLength, Func<BusinessProfileContent, string?> Read)> Fields { get; } =
    [
        ("taxCode", TaxCodeMaxLength, core => core.TaxCode),
        ("address", AddressMaxLength, core => core.Address),
        ("phone", PhoneMaxLength, core => core.Phone),
        ("fax", FaxMaxLength, core => core.Fax),
        ("email", EmailMaxLength, core => core.Email),
        ("website", WebsiteMaxLength, core => core.Website),
        ("logoUrl", LogoUrlMaxLength, core => core.LogoUrl),
        ("representative", RepresentativeMaxLength, core => core.Representative),
        ("representativeTitle", RepresentativeTitleMaxLength, core => core.RepresentativeTitle),
        ("bankAccount", BankAccountMaxLength, core => core.BankAccount),
        ("bankName", BankNameMaxLength, core => core.BankName),
        ("province", ProvinceMaxLength, core => core.Province),
        ("paymentCode", PaymentCodeMaxLength, core => core.PaymentCode),
        ("legalRepPhone", LegalRepPhoneMaxLength, core => core.LegalRepPhone),
        ("legalRepPassport", LegalRepPassportMaxLength, core => core.LegalRepPassport),
        ("identityCard", IdentityCardMaxLength, core => core.IdentityCard),
    ];
}
