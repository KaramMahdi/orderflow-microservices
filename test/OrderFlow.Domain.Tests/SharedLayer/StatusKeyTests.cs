using Domain.Shared.Layer.Constants;
using Domain.Shared.Layer.Localization;
using OrderFlow.Domain.Shared.Files;
using OrderFlow.Domain.Shared.Notifications;
using OrderFlow.Domain.Shared.Orders;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Domain.Tests.SharedLayer;

/// <summary>Every status has a word of its own for the messages (ADR-0021). TranslationSeedFileTests checks that the word has its texts.</summary>
public sealed class StatusKeyTests
{
    [Fact]
    public void EveryStatusHasItsWord()
    {
        AssertWords<OrderStatus>(Modules.Orders, OrderStatusKeys.For);
        AssertWords<PaymentStatus>(Modules.Payments, PaymentStatusKeys.For);
        AssertWords<FileStatus>(Modules.Files, FileStatusKeys.For);
        AssertWords<NotificationStatus>(Modules.Notifications, NotificationStatusKeys.For);
    }

    private static void AssertWords<TStatus>(string module, Func<TStatus, MessageKey> find)
        where TStatus : struct, Enum =>
        Assert.All(Enum.GetValues<TStatus>(), status => Assert.Equal(new MessageKey(module, status.ToString(), typeof(TStatus).Name), find(status)));
}
