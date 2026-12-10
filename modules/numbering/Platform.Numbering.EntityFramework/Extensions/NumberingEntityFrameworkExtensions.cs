using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.DDD.Domain.Repositories;
using Platform.Numbering.EntityFramework.Persistence;
using Platform.Numbering.Extensions;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.EntityFramework.Extensions;

/// <summary>Đăng ký EF store cho Numbering.</summary>
public static class NumberingEntityFrameworkExtensions
{
    /// <summary>Đăng ký <see cref="NumberingStore{TUnitOfWork}"/> làm <see cref="INumberingStore"/>.</summary>
    public static PlatformNumberingBuilder UseEntityFramework<TUnitOfWork>(this PlatformNumberingBuilder builder)
        where TUnitOfWork : class, IUnitOfWork
    {
        builder.HostBuilder.Services.TryAddScoped<INumberingStore, NumberingStore<TUnitOfWork>>();
        return builder;
    }
}
