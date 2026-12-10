using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication;
using Platform.Authentication.Identity;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Authorization.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.IdentityAdmin.Abstractions;
using Platform.Modules.IdentityAdmin.Authorization;

namespace Platform.Modules.IdentityAdmin.Services;

public sealed class IdentityInstallService(
    IPlatformIdentityStore store,
    PlatformIdentityManagers platformIdentity,
    AuthorizationDataSeeder seeder,
    OperandValidator operandValidator,
    SystemAuthorizationAligner aligner,
    IPasswordPolicyValidator passwordPolicy) : ISystemInstallService
{
    public const string DisplayNameClaimType = IdentityClaimTypes.DisplayName;

    public async Task<Guid> InstallAsync(IdentityInstallRequest request, CancellationToken cancellationToken = default)
    {
        var missingInput = string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password);
        if (missingInput)
            throw new BadRequestException(IdentityAdminErrorCode.InstallInputRequired);

        var context = GetDb();
        await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
        await context.SeedAsync(seeder.BuildCatalog(), operandValidator, cancellationToken).ConfigureAwait(false);

        if (await context.Users.AnyAsync(cancellationToken).ConfigureAwait(false))
            throw new ConflictException(IdentityAdminErrorCode.AlreadyInstalled);

        var password = await passwordPolicy.ValidateAsync(request.Password, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        if (!password.Succeeded)
            throw InvalidPassword(password.Errors);

        var strategy = context.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (await context.Users.AnyAsync(cancellationToken).ConfigureAwait(false))
                    throw new ConflictException(IdentityAdminErrorCode.AlreadyInstalled);

                var user = new User
                {
                    Id = Guid.CreateVersion7(),
                    UserName = request.UserName.Trim(),
                    TenantId = null,
                    OrgId = null,
                };
                var created = await platformIdentity.Users.CreateAsync(user, request.Password).ConfigureAwait(false);
                if (!created.Succeeded)
                {
                    throw InvalidPassword(created.Errors.Select(error => error.Description).ToArray());
                }

                var adminRole = await platformIdentity.Roles.FindByNameAsync(SystemAuthorizationAligner.AdminRole).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Thiếu role ADMIN sau seed.");
                var adminAssigned = await platformIdentity.Users.AddToRoleAsync(user, adminRole.Name!).ConfigureAwait(false);
                if (!adminAssigned.Succeeded)
                {
                    throw InvalidPassword(adminAssigned.Errors.Select(error => error.Description).ToArray());
                }

                if (!string.IsNullOrWhiteSpace(request.DisplayName))
                {
                    await platformIdentity.Users.AddClaimAsync(user, new Claim(DisplayNameClaimType, request.DisplayName.Trim()))
                        .ConfigureAwait(false);
                }

                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                await aligner.AlignAsync(cancellationToken).ConfigureAwait(false);
                return user.Id;
            }).ConfigureAwait(false);
        }
        catch (DbUpdateException ex)
        {
            // Hai request cài đặt cùng lúc: bản ghi user đã có ⇒ coi là đã cài.
            throw new ConflictException(IdentityAdminErrorCode.AlreadyInstalled, innerException: ex);
        }
    }

    /// <summary>Danh sách lỗi chính sách mật khẩu đi ở <c>data</c> của envelope lỗi.</summary>
    private static BadRequestException InvalidPassword(IReadOnlyList<string> errors) =>
        new(IdentityAdminErrorCode.InstallPasswordInvalid) { Content = errors };

    private IdentityDbContextBase GetDb() => store.DbContext;
}
