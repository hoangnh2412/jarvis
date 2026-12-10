using Microsoft.EntityFrameworkCore;

namespace Platform.Modules.BusinessProfile.EntityFramework;

public sealed class EfBusinessProfileStore(IBusinessProfileDbContextProvider dbProvider) : IBusinessProfileStore
{
    public async Task<BusinessProfileContent?> GetAsync(BusinessProfileOwner owner, CancellationToken cancellationToken = default)
    {
        var entity = await dbProvider.DbContext.Set<BusinessProfileEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(row => row.OwnerType == owner.Type && row.OwnerId == owner.Id, cancellationToken)
            .ConfigureAwait(false);
        return entity is null ? null : Map(entity);
    }

    public async Task SaveAsync(BusinessProfileOwner owner, BusinessProfileContent content, Guid tenantId, Guid? orgId, Guid userId, CancellationToken cancellationToken = default)
    {
        var db = dbProvider.DbContext;
        var entity = await db.Set<BusinessProfileEntity>()
            .FirstOrDefaultAsync(row => row.OwnerType == owner.Type && row.OwnerId == owner.Id, cancellationToken)
            .ConfigureAwait(false);
        var now = DateTime.UtcNow;
        if (entity is null)
        {
            entity = new BusinessProfileEntity
            {
                Id = Guid.NewGuid(),
                OwnerType = owner.Type,
                OwnerId = owner.Id,
                TenantId = tenantId,
                OrgId = orgId,
                CreatedAt = now,
                CreatedBy = userId,
            };
            db.Set<BusinessProfileEntity>().Add(entity);
        }

        Apply(entity, content);
        entity.UpdatedAt = now;
        entity.UpdatedBy = userId;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> ExistsTaxCodeAsync(Guid tenantId, Guid? orgId, string taxCode, BusinessProfileOwner? excludeOwner, CancellationToken cancellationToken = default)
    {
        var query = dbProvider.DbContext.Set<BusinessProfileEntity>()
            .AsNoTracking()
            .Where(row => row.TenantId == tenantId && row.OrgId == orgId && row.TaxCode == taxCode);

        if (excludeOwner is { } owner)
            query = query.Where(row => !(row.OwnerType == owner.Type && row.OwnerId == owner.Id));

        return await query.AnyAsync(cancellationToken).ConfigureAwait(false);
    }

    private static BusinessProfileContent Map(BusinessProfileEntity entity) => new()
    {
        TaxCode = entity.TaxCode,
        Address = entity.Address,
        Phone = entity.Phone,
        Fax = entity.Fax,
        Email = entity.Email,
        Website = entity.Website,
        LogoUrl = entity.LogoUrl,
        Representative = entity.Representative,
        RepresentativeTitle = entity.RepresentativeTitle,
        BankAccount = entity.BankAccount,
        BankName = entity.BankName,
        Province = entity.Province,
        PaymentCode = entity.PaymentCode,
        LegalRepPhone = entity.LegalRepPhone,
        LegalRepDob = entity.LegalRepDob,
        LegalRepPassport = entity.LegalRepPassport,
        IdentityCard = entity.IdentityCard,
        UseIdentityCard = entity.UseIdentityCard,
        LegalRepGender = entity.LegalRepGender,
    };

    private static void Apply(BusinessProfileEntity entity, BusinessProfileContent content)
    {
        entity.TaxCode = content.TaxCode ?? string.Empty;
        entity.Address = content.Address;
        entity.Phone = content.Phone;
        entity.Fax = content.Fax;
        entity.Email = content.Email;
        entity.Website = content.Website;
        entity.LogoUrl = content.LogoUrl;
        entity.Representative = content.Representative;
        entity.RepresentativeTitle = content.RepresentativeTitle;
        entity.BankAccount = content.BankAccount;
        entity.BankName = content.BankName;
        entity.Province = content.Province;
        entity.PaymentCode = content.PaymentCode;
        entity.LegalRepPhone = content.LegalRepPhone;
        entity.LegalRepDob = content.LegalRepDob;
        entity.LegalRepPassport = content.LegalRepPassport;
        entity.IdentityCard = content.IdentityCard;
        entity.UseIdentityCard = content.UseIdentityCard;
        entity.LegalRepGender = content.LegalRepGender;
    }
}