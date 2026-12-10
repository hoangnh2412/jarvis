using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;

namespace Platform.Modules.IdentityAdmin.Services;

/// <summary>
/// UserManager/RoleManager gắn <see cref="IPlatformIdentityStore"/> (Master), tách khỏi EF Identity store của app tenant.
/// </summary>
public sealed class PlatformIdentityManagers
{
    private readonly Lazy<UserManager<User>> users;
    private readonly Lazy<RoleManager<Role>> roles;

    /// <summary>Inject trực tiếp — dùng trong unit test (Moq UserManager/RoleManager).</summary>
    internal PlatformIdentityManagers(UserManager<User> users, RoleManager<Role> roles)
    {
        this.users = new Lazy<UserManager<User>>(() => users);
        this.roles = new Lazy<RoleManager<Role>>(() => roles);
    }

    public PlatformIdentityManagers(
        IPlatformIdentityStore store,
        IOptions<IdentityOptions> identityOptions,
        IPasswordHasher<User> passwordHasher,
        IEnumerable<IUserValidator<User>> userValidators,
        IEnumerable<IPasswordValidator<User>> passwordValidators,
        ILookupNormalizer lookupNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(store);
        users = new Lazy<UserManager<User>>(() => CreateUserManager(
            store.DbContext,
            identityOptions,
            passwordHasher,
            userValidators,
            passwordValidators,
            lookupNormalizer,
            errors,
            services,
            loggerFactory));
        roles = new Lazy<RoleManager<Role>>(() => CreateRoleManager(
            store.DbContext,
            lookupNormalizer,
            errors,
            loggerFactory));
    }

    public UserManager<User> Users => users.Value;

    public RoleManager<Role> Roles => roles.Value;

    private static UserManager<User> CreateUserManager(
        IdentityDbContextBase context,
        IOptions<IdentityOptions> identityOptions,
        IPasswordHasher<User> passwordHasher,
        IEnumerable<IUserValidator<User>> userValidators,
        IEnumerable<IPasswordValidator<User>> passwordValidators,
        ILookupNormalizer lookupNormalizer,
        IdentityErrorDescriber errors,
        IServiceProvider services,
        ILoggerFactory loggerFactory)
    {
        var userStore = new UserStore<User, Role, IdentityDbContextBase, Guid>(context);
        return new UserManager<User>(
            userStore,
            identityOptions,
            passwordHasher,
            userValidators,
            passwordValidators,
            lookupNormalizer,
            errors,
            services,
            loggerFactory.CreateLogger<UserManager<User>>());
    }

    private static RoleManager<Role> CreateRoleManager(
        IdentityDbContextBase context,
        ILookupNormalizer lookupNormalizer,
        IdentityErrorDescriber errors,
        ILoggerFactory loggerFactory)
    {
        var roleStore = new RoleStore<Role, IdentityDbContextBase, Guid>(context);
        return new RoleManager<Role>(
            roleStore,
            [],
            lookupNormalizer,
            errors,
            loggerFactory.CreateLogger<RoleManager<Role>>());
    }
}
