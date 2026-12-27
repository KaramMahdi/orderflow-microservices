using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.ValueObjects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OrderFlow.Application.Payments;
using OrderFlow.Domain.Shared.Payments;

namespace Payments.Infrastructure.Tests;

/// <summary>The adapter of the simulated provider, registered as in the host, with each outcome of its settings.</summary>
public sealed class SimulatedPaymentGatewayTests
{
    private const string OutcomeSetting = "Payments:SimulatedProvider:Outcome";
    private const string TimeoutSetting = "Payments:SimulatedProvider:Timeout";

    private static readonly ChargeRequest Charge = new("key-1", Money.Create(12.5m, "JOD"));
    private static readonly RefundRequest Refund = new("sim_key-1", Charge.Amount);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>The settings of the host file: the payments succeed.</summary>
    [Fact]
    public async Task TheHostSettingsCollectAndRefund()
    {
        using var host = BuildHost();
        await host.StartAsync(CancellationToken);
        var gateway = GatewayOf(host);

        var result = await gateway.ChargeAsync(Charge, CancellationToken);
        await gateway.RefundAsync(Refund, CancellationToken);

        Assert.Equal((Refund.ProviderReference, Charge.Amount, null), (result.ProviderReference, result.CollectedAmount, result.FailureReason));
    }

    /// <summary>One key is one payment, also after a restart: this is why an attempt without an answer can be repeated.</summary>
    [Fact]
    public async Task TheSameKeyIsTheSamePayment()
    {
        using var first = BuildHost();
        using var restarted = BuildHost();

        var reference = (await GatewayOf(first).ChargeAsync(Charge, CancellationToken)).ProviderReference;

        Assert.Equal(reference, (await GatewayOf(restarted).ChargeAsync(Charge, CancellationToken)).ProviderReference);
        Assert.NotEqual(reference, (await GatewayOf(first).ChargeAsync(Charge with { AttemptKey = "key-2" }, CancellationToken)).ProviderReference);
    }

    /// <summary>What the job of the abandoned payments asks.</summary>
    [Theory]
    [InlineData("Success")]
    [InlineData("Failure")]
    public async Task ALookupHasTheResultOfTheCharge(string outcome)
    {
        using var host = BuildHost((OutcomeSetting, outcome));

        Assert.Equal(await GatewayOf(host).ChargeAsync(Charge, CancellationToken), await GatewayOf(host).FindChargeAsync(Charge, CancellationToken));
    }

    [Fact]
    public async Task ADeclinedPaymentIsAResult()
    {
        using var host = BuildHost((OutcomeSetting, "Failure"));

        var result = await GatewayOf(host).ChargeAsync(Charge, CancellationToken);

        Assert.Null(result.CollectedAmount);
        Assert.Equal((Refund.ProviderReference, "simulated_decline"), (result.ProviderReference, result.FailureReason));
    }

    [Fact]
    public async Task ARefusedRefundIsUnavailableWithTheOriginalException()
    {
        using var host = BuildHost((OutcomeSetting, "Failure"));

        var original = await AssertUnavailableAsync(() => GatewayOf(host).RefundAsync(Refund, CancellationToken));

        Assert.Equal("SimulatedProviderException", original.GetType().Name);
    }

    [Fact]
    public async Task NoAnswerInTimeIsUnavailableWithTheOriginalException()
    {
        using var host = BuildHost((OutcomeSetting, "Timeout"), (TimeoutSetting, "00:00:00.1"));

        Assert.IsAssignableFrom<OperationCanceledException>(await AssertUnavailableAsync(() => GatewayOf(host).ChargeAsync(Charge, CancellationToken)));
        Assert.IsAssignableFrom<OperationCanceledException>(await AssertUnavailableAsync(() => GatewayOf(host).RefundAsync(Refund, CancellationToken)));
        Assert.IsAssignableFrom<OperationCanceledException>(await AssertUnavailableAsync(() => GatewayOf(host).FindChargeAsync(Charge, CancellationToken)));
    }

    [Fact]
    public async Task ACancelledCallIsNotAFailureOfTheProvider()
    {
        using var host = BuildHost((OutcomeSetting, "Timeout"));
        using var caller = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatewayOf(host).ChargeAsync(Charge, caller.Token));
    }

    [Theory]
    [InlineData(OutcomeSetting, null)]
    [InlineData(OutcomeSetting, "4")]
    [InlineData(TimeoutSetting, "00:00:00")]
    [InlineData(TimeoutSetting, "00:01:01")]
    public async Task AWrongValueStopsTheStart(string key, string? value)
    {
        using var host = BuildHost((key, value));

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(CancellationToken));
    }

    private static async Task<Exception> AssertUnavailableAsync(Func<Task> call)
    {
        var error = await Assert.ThrowsAsync<ErrorException>(call);
        Assert.Equal((ErrorCode.ServiceUnavailable, PaymentsMessageKeys.ProviderUnavailable), (error.Code, error.Key));

        return error.InnerException!;
    }

    private static IPaymentGateway GatewayOf(IHost host) => host.Services.GetRequiredService<IPaymentGateway>();

    private static IHost BuildHost(params (string Key, string? Value)[] settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Configuration
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "RepositoryFiles", "host.appsettings.json"))
            .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Key, setting.Value)));
        builder.Services.AddPaymentsInfrastructure(builder.Configuration);

        return builder.Build();
    }
}
