using Microsoft.EntityFrameworkCore;
using OrderFlow.Domain.Payments;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Payments;

/// <summary>The EF Core repository of <see cref="Payment"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class PaymentRepository(OrderFlowDbContext dbContext) : EfRepository<Payment>(dbContext), IPaymentRepository
{
    /// <inheritdoc />
    protected override IQueryable<Payment> WithChildren(IQueryable<Payment> query) => query.Include(payment => payment.Attempts.OrderBy(attempt => attempt.CreationTime));
}
