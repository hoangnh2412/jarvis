using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Application.Contracts.Commands;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account.Abstractions;
using Microsoft.AspNetCore.Http;
using Platform.Modules.Account.Services;
using Platform.Orgs.Abstractions;
using Platform.Tenants.Services;

namespace Platform.Modules.Account.Commands;

public sealed class AppLoginCommandHandler(
    ITenantManager tenants,
    IOrgCatalog orgs,
    IAppIdentityStore tenantIdentity,
    IPasswordHasher<User> passwordHasher,
    AccountAccessTokenIssuer tokens,
    ICatalogLockReader locks,
    ICurrentTenantAccessor tenantAccessor,
    IOptions<IdentityOptions> identityOptions,
    IHttpContextAccessor httpContextAccessor,
    IOptions<SessionOptions> sessionOptions) : IAsyncCommandHandler<AppLoginCommand, AppLoginResult>
{
    public async Task<AppLoginResult> HandleAsync(AppLoginCommand command, CancellationToken cancellationToken)
    {
        if (command.TenantId is not Guid tenantId || tenantId == Guid.Empty)
            throw new BadRequestException(AccountErrorCode.LoginTenantRequired);

        if (command.OrgId is not Guid orgId || orgId == Guid.Empty)
            throw new BadRequestException(AccountErrorCode.LoginOrgRequired);

        if (string.IsNullOrWhiteSpace(command.UserName) || string.IsNullOrWhiteSpace(command.Password))
            throw new BadRequestException(AccountErrorCode.LoginInputRequired);

        var tenant = await tenants.GetByIdAsync(tenantId, cancellationToken).ConfigureAwait(false)
            ?? throw new BusinessException(AccountErrorCode.TenantUnavailable);

        var org = await orgs.GetAsync(orgId, tenant.Id, cancellationToken).ConfigureAwait(false)
            ?? throw new BusinessException(AccountErrorCode.OrgUnavailable);

        // Chưa có token nên identity không có claim tenant — ghim tenant đã kiểm để kết nối identity trỏ đúng CSDL
        // của tenant đó, không theo header / query (ADR 2026-11-19 realm-scope-lock D2.1).
        using var tenantScope = tenantAccessor.BeginScope(tenant.Id);
        var tenantDb = tenantIdentity.DbContext;
        var normalized = command.UserName.Trim().ToUpperInvariant();
        var user = await tenantDb.Users
            .FirstOrDefaultAsync(
                row => row.NormalizedUserName == normalized && row.TenantId == tenant.Id,
                cancellationToken)
            .ConfigureAwait(false);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash))
            throw new BusinessException(AccountErrorCode.InvalidCredentials);

        if (user.LockoutEnd is DateTimeOffset lockedUntil && lockedUntil > DateTimeOffset.UtcNow)
            throw new BusinessException(AccountErrorCode.AccountLocked);

        var verified = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, command.Password);
        if (verified == PasswordVerificationResult.Failed)
        {
            // F02: sử dụng logic lockout tương đương UserManager.AccessFailedAsync() —
            // tăng AccessFailedCount, nếu đạt ngưỡng MaxFailedAccessAttempts thì khoá tài khoản.
            user.AccessFailedCount += 1;
            var lockoutOptions = identityOptions.Value.Lockout;
            if (user.LockoutEnabled && user.AccessFailedCount >= lockoutOptions.MaxFailedAccessAttempts)
            {
                user.LockoutEnd = DateTimeOffset.UtcNow.Add(lockoutOptions.DefaultLockoutTimeSpan);
                user.AccessFailedCount = 0;
            }
            await tenantDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            if (user.LockoutEnd is DateTimeOffset newLock && newLock > DateTimeOffset.UtcNow)
                throw new BusinessException(AccountErrorCode.AccountLocked);

            throw new BusinessException(AccountErrorCode.InvalidCredentials);
        }

        // Phiên luôn mang tenant/org của hồ sơ tài khoản — request chỉ dùng để tìm tài khoản.
        if (user.OrgId is not Guid assignedOrg || assignedOrg != org.Id)
            throw new BusinessException(AccountErrorCode.InvalidCredentials);

        // Kiểm khoá sau mật khẩu để người chưa đăng nhập không dò được trạng thái tenant / org (ADR 2026-11-19 D4).
        var readOnly = await AppSessionLock
            .RequireUsableAsync(locks, tenant.Id, org.Id, cancellationToken)
            .ConfigureAwait(false);

        // F02: reset access-failed counter on success (tương đương ResetAccessFailedCountAsync).
        if (user.AccessFailedCount != 0)
        {
            user.AccessFailedCount = 0;
            await tenantDb.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        // BR-012/013/015: tạo phiên đăng nhập, Id phiên dùng làm jti để có thể xem/thu hồi sau này.
        var sessionId = await UserSessions.CreateAsync(
            tenantDb,
            user.Id,
            AccountRealms.App,
            tenant.Id,
            org.Id,
            tokens.GetAccessTokenLifetime(),
            DeviceInfoHelper.Extract(httpContextAccessor.HttpContext),
            sessionOptions.Value.MaxConcurrentSessions,
            cancellationToken).ConfigureAwait(false);

        var refreshToken = await AppRefreshTokens.IssueAsync(tenantDb, user.Id, cancellationToken).ConfigureAwait(false);
        return new AppLoginResult(
            tokens.Issue(user, AccountRealms.App, includeTenantClaim: true, readOnly: readOnly, sessionId: sessionId),
            refreshToken,
            user.Id,
            tenant.Id,
            org.Id);
    }
}
