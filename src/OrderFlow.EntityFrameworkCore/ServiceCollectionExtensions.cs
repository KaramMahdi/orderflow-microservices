using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Domain.Shared.Layer.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
using OrderFlow.EntityFrameworkCore.Localization;
using OrderFlow.EntityFrameworkCore.Notifications;
using OrderFlow.EntityFrameworkCore.Orders;
using OrderFlow.EntityFrameworkCore.Payments;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore;

/// <summary>Registers the database layer in the composition root.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the context, the repositories, the message provider and the exception mapper. The caller also registers
    /// the request context.
    /// </summary>
    /// <param name="services">The services.</param>
    public static IServiceCollection AddOrderFlowEntityFrameworkCore(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddScoped<AuditedUpdater>();
        services.AddDbContext<OrderFlowDbContext>((provider, options) => options
            .UseSqlServer(ReadConnectionString(provider.GetRequiredService<IConfiguration>()))
            .AddInterceptors(provider.GetRequiredService<AuditSaveChangesInterceptor>()));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IAsyncQueryableExecuter, EfAsyncQueryableExecuter>();
        services.AddSingleton<IExceptionMapper, EfExceptionMapper>();

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IStockItemRepository, StockItemRepository>();
        services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IFileRecordRepository, FileRecordRepository>();
        services.AddScoped<ITranslationRepository, TranslationRepository>();
        services.AddScoped<IOrderNumberCounterRepository, OrderNumberCounterRepository>();

        services.AddScoped<IOrderNumberGenerator, OrderNumberGenerator>();
        services.AddScoped<IMessageProvider, TranslationMessageProvider>();

        return services;
    }

    private static string ReadConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringNames.Default);

        return string.IsNullOrWhiteSpace(connectionString)
            ? throw new InvalidOperationException($"The connection string '{ConnectionStringNames.Default}' is not set.")
            : connectionString;
    }
}
