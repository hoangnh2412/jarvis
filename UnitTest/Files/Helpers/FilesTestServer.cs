using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Platform.BlobStoring;
using Platform.BlobStoring.Extensions;
using Platform.Modules.Files.API.Extensions;
using Platform.Modules.Files.Extensions;
using Platform.Mvc.ExceptionHandling;
using UnitTest.Infrastructure;

namespace UnitTest.Files.Helpers;

/// <summary>Minimal in-memory host exposing Files HTTP API (FileSystem provider).</summary>
public sealed class FilesTestServer : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly string _rootPath;

    public HttpClient Client { get; }

    public string RootPath => _rootPath;

    private FilesTestServer(WebApplication app, HttpClient client, string rootPath)
    {
        _app = app;
        Client = client;
        _rootPath = rootPath;
    }

    /// <param name="useResponseWrapper">Bọc response bằng <see cref="ApiResponseWrapperMiddleware"/> như host thật — cần cho test luồng lỗi.</param>
    public static async Task<FilesTestServer> CreateAsync(string? rootPath = null, bool useResponseWrapper = false)
    {
        rootPath ??= Path.Combine(Path.GetTempPath(), "platform-files-http", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(rootPath);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development,
        });
        builder.WebHost.UseTestServer();

        builder.AddCoreBlobStoring(o => o.DefaultProvider = nameof(BlobStoringType.FileSystem))
            .UseFileSystem(fs => fs.RootPath = rootPath);

        builder.AddCoreFiles()
            .UseFileSystemTree()
            .UseHttpApi();

        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(2, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
        });

        // Controller Files thuộc vùng App (ADR 2026-11-19 D1) — mọi request đăng nhập sẵn với realm=app.
        TestRealmAuthentication.AddAppRealm(builder.Services);

        if (useResponseWrapper)
            ConfigureResponseWrapper(builder.Services);

        var app = builder.Build();
        if (useResponseWrapper)
            app.UseMiddleware<ApiResponseWrapperMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.StartAsync().ConfigureAwait(false);

        return new FilesTestServer(app, app.GetTestClient(), rootPath);
    }

    /// <summary>JSON camelCase như host Platform — envelope lỗi đọc được <c>code</c> / <c>error.message</c>.</summary>
    public static void ConfigureResponseWrapper(IServiceCollection services) =>
        services.Configure<MvcNewtonsoftJsonOptions>(options =>
        {
            options.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
            options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
        });

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync().ConfigureAwait(false);
        await _app.DisposeAsync().ConfigureAwait(false);

        if (Directory.Exists(_rootPath))
            Directory.Delete(_rootPath, recursive: true);
    }
}
