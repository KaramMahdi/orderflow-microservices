using System.Linq.Expressions;
using Domain.Shared.Layer.Specifications;
using OrderFlow.Domain.Shared.Payments;

namespace OrderFlow.Domain.Payments.Specifications;

/// <summary>The payments of an order.</summary>
/// <param name="orderId">The order.</param>
public sealed class PaymentsOfOrderSpecification(Guid orderId) : Specification<Payment>
{
    /// <inheritdoc />
    public override Expression<Func<Payment, bool>> ToExpression() => payment => payment.OrderId == orderId;
}

/// <summary>The completed payments.</summary>
public sealed class CompletedPaymentsSpecification : Specification<Payment>
{
    /// <inheritdoc />
    public override Expression<Func<Payment, bool>> ToExpression() => payment => payment.Status == PaymentStatus.Completed;
}

/// <summary>The payments that still accept attempts: Pending, or Failed.</summary>
public sealed class OpenPaymentsSpecification : Specification<Payment>
{
    /// <inheritdoc />
    public override Expression<Func<Payment, bool>> ToExpression() =>
        payment => payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Failed;
}

/// <summary>The payments whose provider was asked at or before a time and whose answer is still not on record (the job, ADR-0001).</summary>
/// <param name="askedBefore">The time.</param>
public sealed class AbandonedPaymentsSpecification(DateTime askedBefore) : Specification<Payment>
{
    /// <inheritdoc />
    public override Expression<Func<Payment, bool>> ToExpression() => payment => payment.ProviderAskedAt <= askedBefore;
}

/// <summary>The payment with a provider reference (provider callbacks).</summary>
/// <param name="providerReference">The provider reference.</param>
public sealed class PaymentByProviderReferenceSpecification(string providerReference) : Specification<Payment>
{
    /// <inheritdoc />
    public override Expression<Func<Payment, bool>> ToExpression() => payment => payment.ProviderReference == providerReference;
}
