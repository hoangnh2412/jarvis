namespace Platform.Modules.Account.DependencyInjection;

using Platform.Authentication;
using Platform.Caching;
using Platform.Modules.Account.Abstractions;
using Platform.Modules.Account.Commands;
using Platform.Modules.Account.Queries;
using Platform.Modules.Account.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.DDD.Application.Contracts.Commands;
using Platform.Modules.IdentityAdmin.Abstractions;
using Platform.DDD.Application.Contracts.Queries;

public static class AccountDependencyInjection
{
    public static IServiceCollection AddAccountApplication(this IServiceCollection services)
    {
        services.AddScoped<IEmailSender, LoggingEmailSender>();
        services.AddScoped<IPlatformLoginCatalogService, PlatformLoginCatalogService>();
        services.AddScoped<AccountAccessTokenIssuer>();

        // BR-012: jti revocation cache (Platform.Caching). Đăng ký cache item nếu host chưa có sẵn —
        // không ghi đè nếu một module khác đã đăng ký cùng tên (PostConfigure áp dụng sau cùng).
        services.TryAddScoped<IRevokedSessionCache, CacheRevokedSessionCache>();
        services.PostConfigure<PlatformCacheOptions>(options =>
        {
            if (!options.Items.ContainsKey(CacheRevokedSessionCache.CacheItemName))
            {
                options.Items[CacheRevokedSessionCache.CacheItemName] = new CacheEntryOption
                {
                    Key = "iam:revoked-session:{sessionId}",
                };
            }
        });

        services.TryAddScoped<UserOrgScopeService>();
        services.TryAddScoped<IAccountMeService>(sp => sp.GetRequiredService<UserOrgScopeService>());
        services.TryAddScoped<IUserOrgScopeAdminService>(sp => sp.GetRequiredService<UserOrgScopeService>());

        services.AddScoped<PlatformLoginCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<PlatformLoginCommand, LoginResponse>>(
            provider => provider.GetRequiredService<PlatformLoginCommandHandler>());

        services.AddScoped<AppLoginCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<AppLoginCommand, AppLoginResult>>(
            provider => provider.GetRequiredService<AppLoginCommandHandler>());

        services.AddScoped<AppRefreshTokenCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<AppRefreshTokenCommand, AppLoginResult>>(
            provider => provider.GetRequiredService<AppRefreshTokenCommandHandler>());

        // F03: refresh token cho Platform (BR-011).
        services.AddScoped<PlatformRefreshTokenCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<PlatformRefreshTokenCommand, LoginResponse>>(
            provider => provider.GetRequiredService<PlatformRefreshTokenCommandHandler>());

        services.AddScoped<LogoutCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<LogoutCommand>>(
            provider => provider.GetRequiredService<LogoutCommandHandler>());

        // BR-014: đăng ký thiếu từ step 06 — ForceLogoutUser API gọi qua dispatcher sẽ lỗi nếu không có dòng này.
        services.AddScoped<ForceLogoutCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<ForceLogoutCommand>>(
            provider => provider.GetRequiredService<ForceLogoutCommandHandler>());

        services.AddScoped<ChangePasswordCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<ChangePasswordCommand>>(
            provider => provider.GetRequiredService<ChangePasswordCommandHandler>());

        services.AddScoped<ForgotPasswordCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<ForgotPasswordCommand>>(
            provider => provider.GetRequiredService<ForgotPasswordCommandHandler>());

        services.AddScoped<ResetPasswordCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<ResetPasswordCommand>>(
            provider => provider.GetRequiredService<ResetPasswordCommandHandler>());

        services.AddScoped<UpdateProfileCommandHandler>();
        services.AddScoped<IAsyncCommandHandler<UpdateProfileCommand>>(
            provider => provider.GetRequiredService<UpdateProfileCommandHandler>());

        services.AddScoped<GetMyProfileQueryHandler>();
        services.AddScoped<IAsyncQueryHandler<GetMyProfileQuery, MyProfileResponse>>(
            provider => provider.GetRequiredService<GetMyProfileQueryHandler>());

        return services;
    }
}
