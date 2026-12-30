using Domain.Shared.Layer.Storage;
using Mapster;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Catalog;
using OrderFlow.Application.Contracts.Catalog;
using OrderFlow.Application.Contracts.Customers;
using OrderFlow.Application.Contracts.Files;
using OrderFlow.Application.Contracts.Identity;
using OrderFlow.Application.Contracts.Notifications;
using OrderFlow.Application.Contracts.Orders;
using OrderFlow.Application.Contracts.Payments;
using OrderFlow.Application.Customers;
using OrderFlow.Application.Errors;
using OrderFlow.Application.Exports;
using OrderFlow.Application.Files;
using OrderFlow.Application.Identity;
using OrderFlow.Application.Jobs;
using OrderFlow.Application.Notifications;
using OrderFlow.Application.Orders;
using OrderFlow.Application.Paging;
using OrderFlow.Application.Payments;
using OrderFlow.Application.Validation;
using OrderFlow.Domain.Catalog;
using OrderFlow.Domain.Customers;
using OrderFlow.Domain.Orders;
using OrderFlow.Domain.Payments;

namespace OrderFlow.Application;

/// <summary>Registers the Application layer in the composition root.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Binds the options of this layer. The host does not start when a value is missing or wrong.</summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds the sections.</param>
    public static IServiceCollection AddOrderFlowApplicationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<PagingOptions>().Bind(configuration.GetSection(PagingOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ExportOptions>().Bind(configuration.GetSection(ExportOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<CurrencyOptions>().Bind(configuration.GetSection(CurrencyOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ExchangeRateOptions>().Bind(configuration.GetSection(ExchangeRateOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<StockOptions>().Bind(configuration.GetSection(StockOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<PaymentOptions>().Bind(configuration.GetSection(PaymentOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<FileStorageOptions>().Bind(configuration.GetSection(FileStorageOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<JobScheduleOptions>().Bind(configuration.GetSection(JobScheduleOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();

        return services;
    }

    /// <summary>
    /// Registers the application services, the domain managers, the validators and the mappings. The caller also
    /// registers the repositories, the unit of work, the executer, the order number generator, the
    /// user directory, the payment gateway, the exchange rate provider, the file storage, the file scanner, the clock and the request context.
    /// </summary>
    /// <param name="services">The services.</param>
    public static IServiceCollection AddOrderFlowApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ICategoryAppService, CategoryAppService>();
        services.AddScoped<IProductAppService, ProductAppService>();
        services.AddScoped<ICurrencyAppService, CurrencyAppService>();
        services.AddScoped<IExchangeRateAppService, ExchangeRateAppService>();
        services.AddScoped<IStockAppService, StockAppService>();
        services.AddScoped<ICustomerAppService, CustomerAppService>();
        services.AddScoped<IOrderAppService, OrderAppService>();
        services.AddScoped<IPaymentAppService, PaymentAppService>();
        services.AddScoped<INotificationAppService, NotificationAppService>();
        services.AddScoped<IFileAppService, FileAppService>();
        services.AddScoped<IUserAppService, UserAppService>();

        services.AddScoped<CategoryManager>();
        services.AddScoped<ProductManager>();
        services.AddScoped<StockManager>();
        services.AddScoped<CustomerManager>();
        services.AddScoped<OrderManager>();
        services.AddScoped<PaymentManager>();

        services.AddScoped<IOrderTotalReader, OrderTotalReader>();
        services.AddScoped<OrderPaymentRecorder>();
        services.AddScoped<ErrorClassifier>();
        services.AddScoped<PriceConverterReader>();
        services.AddScoped<OrderLineReader>();
        services.AddScoped<CurrentCustomerReader>();
        services.AddScoped<FileAccessGuard>();
        services.AddScoped<IFileOwnerAccessChecker, ProductFileAccessChecker>();
        services.AddScoped<IFileOwnerAccessChecker, OrderFileAccessChecker>();
        services.AddScoped<PagedQueryReader>();
        services.AddScoped<KeysetBatchReader>();

        services.AddSingleton<SupportedCurrencies>();

        return services.AddValidators().AddMappings();
    }

    /// <summary>Creates the Mapster configuration of this layer from the IRegister classes.</summary>
    internal static TypeAdapterConfig CreateMappingConfig()
    {
        // A DTO member without a source is an error, not a silent default.
        var config = new TypeAdapterConfig { RequireDestinationMemberSource = true };
        config.Scan(typeof(ServiceCollectionExtensions).Assembly);

        return config;
    }

    private static IServiceCollection AddMappings(this IServiceCollection services)
    {
        services.AddSingleton(CreateMappingConfig());
        services.AddMapster();

        return services;
    }

    private static IServiceCollection AddValidators(this IServiceCollection services)
    {
        var validators =
            from type in typeof(ServiceCollectionExtensions).Assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IInputValidator<>)
            select (contract, type);

        foreach (var (contract, type) in validators)
        {
            services.AddSingleton(contract, type);
        }

        return services;
    }
}
