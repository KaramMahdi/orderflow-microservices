using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;

namespace Shared.Infrastructure.Tests.TestSupport;

/// <summary>The adapters as the host registers them, with its real settings.</summary>
internal static class Adapters
{
    public static IHost BuildHost(params (string Key, string? Value)[] settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Configuration
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), "host.appsettings.json"))
            .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Key, setting.Value)));
        builder.Services.AddSharedFileStorage(builder.Configuration);

        return builder.Build();
    }

    public static TService Create<TService>(params (string Key, string? Value)[] settings)
        where TService : notnull =>
        BuildHost(settings).Services.GetRequiredService<TService>();
}
