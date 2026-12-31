using Domain.Shared.Layer.Context;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;
using Domain.Shared.Layer.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Files;
using OrderFlow.Domain.Notifications;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Payments;
using OrderFlow.EntityFrameworkCore.Auditing;
using OrderFlow.EntityFrameworkCore.Catalog;
using OrderFlow.EntityFrameworkCore.Customers;
using OrderFlow.EntityFrameworkCore.Errors;
using OrderFlow.EntityFrameworkCore.Files;
using OrderFlow.EntityFrameworkCore.Notifications;
using OrderFlow.EntityFrameworkCore.Orders;
using OrderFlow.EntityFrameworkCore.Payments;
using OrderFlow.EntityFrameworkCore.Repositories;
using OrderFlow.EntityFrameworkCore.Tests.TestSupport;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Identity;
using OrderFlow.Application.Payments;
using OrderFlow.Application.Tests.Integration;
using Shared.Infrastructure;

namespace OrderFlow.Application.Tests.TestSupport;

/// <summary>
/// The Application layer on the test database, for one signed-in user. Every call runs in a scope of its own, as
/// a request does, so nothing is read from the change tracker of an earlier call.
/// </summary>
internal sealed class ApplicationHost : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    public ApplicationHost(SqlServerFixture sqlServer, Guid? userId, params (string Key, string Value)[] settings)
    {
        UserId = userId;
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, nameof(RepositoryFiles), "host.appsettings.json"))
            .AddInMemoryCollection([KeyValuePair.Create<string, string?>("FileStorage:RootPath", FilesRoot)])
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value))
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrderFlowApplicationOptions(configuration);
        services.AddOrderFlowApplicationServices();

        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IRequestContext>(new UserRequestContext(this));
        services.AddScoped(provider => sqlServer.CreateContext(provider.GetRequiredService<IRequestContext>(), provider.GetRequiredService<TimeProvider>(), Gate));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<AuditedUpdater>();
        services.AddSingleton<IExceptionMapper, EfExceptionMapper>();
        services.AddSingleton<IAsyncQueryableExecuter, EfAsyncQueryableExecuter>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IStockItemRepository, StockItemRepository>();
        services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IFileRecordRepository, FileRecordRepository>();
        services.AddScoped<IOrderNumberCounterRepository, OrderNumberCounterRepository>();
        services.AddScoped<IOrderNumberGenerator, OrderNumberGenerator>();
        services.AddScoped<KeysetExport>();
        services.AddSingleton<IUserDirectory>(UserDirectory);
        services.AddSingleton<IPaymentGateway>(PaymentGateway);
        services.AddSingleton<IExchangeRateProvider>(ExchangeRates);

        // The real folder of the files. Only ClamAV is replaced: its adapter has tests of its own.
        services.AddSharedFileStorage(configuration);
        services.AddSingleton<IFileScanner>(Scanner);

        // Also proves that the registration of the layer is complete.
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>One folder for every host, as every request has: a file of one user is opened by another one.</summary>
    public static string FilesRoot { get; } = Path.Combine(AppContext.BaseDirectory, "files");

    public Guid? UserId { get; }

    public string[] Roles { get; init; } = [];

    /// <summary>The clock of the application. A test sets it back to create old rows, instead of waiting.</summary>
    public ShiftedClock Clock { get; } = new();

    /// <summary>The statements of the host. A test uses it to put another transaction in the middle of one.</summary>
    public CommandGate Gate { get; } = new();

    /// <summary>Stands for ClamAV.</summary>
    public FakeFileScanner Scanner { get; } = new();

    /// <summary>Stands for the payment provider, whose adapter has tests of its own.</summary>
    public FakePaymentGateway PaymentGateway { get; } = new();

    /// <summary>Stands for the provider of the exchange rates, whose adapter has tests of its own.</summary>
    public FakeExchangeRateProvider ExchangeRates { get; } = new();

    /// <summary>Stands for Keycloak, whose adapter has tests of its own.</summary>
    public FakeUserDirectory UserDirectory { get; } = new();

    public async Task<TResult> CallAsync<TService, TResult>(Func<TService, Task<TResult>> call)
        where TService : notnull
    {
        await using var scope = _services.CreateAsyncScope();

        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public async Task CallAsync<TService>(Func<TService, Task> call)
        where TService : notnull
    {
        await using var scope = _services.CreateAsyncScope();
        await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    /// <summary>Stores aggregates that no application service can create yet.</summary>
    public async Task InsertAsync<TEntity>(params TEntity[] entities)
        where TEntity : class
    {
        await using var scope = _services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<EntityFrameworkCore.OrderFlowDbContext>();
        context.AddRange(entities.Cast<object>());
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    internal sealed class ShiftedClock : TimeProvider
    {
        public TimeSpan Shift { get; set; }

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Shift;
    }

    private sealed class UserRequestContext(ApplicationHost host) : IRequestContext
    {
        public string CorrelationId => "test";

        public Guid? UserId => host.UserId;

        public RequestSource Source => RequestSource.Mobile;

        public string? ClientVersion => null;

        public string Language => Languages.Default;

        public bool IsInRole(string role) => host.Roles.Contains(role);
    }
}

/// <summary>Assertions for <see cref="ErrorException"/>.</summary>
internal static class ErrorAssert
{
    public static void Throws(ErrorCode code, MessageKey key, Action action)
    {
        var exception = Assert.Throws<ErrorException>(action);
        Assert.Equal((code, key), (exception.Code, exception.Key));
    }

    public static async Task<ErrorException> ThrowsAsync(ErrorCode code, MessageKey key, Func<Task> action)
    {
        var exception = await Assert.ThrowsAsync<ErrorException>(action);
        Assert.Equal((code, key), (exception.Code, exception.Key));

        return exception;
    }
}
