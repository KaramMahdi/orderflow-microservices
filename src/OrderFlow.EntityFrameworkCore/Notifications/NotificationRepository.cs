using OrderFlow.Domain.Notifications;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Notifications;

/// <summary>The EF Core repository of <see cref="Notification"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class NotificationRepository(OrderFlowDbContext dbContext) : EfRepository<Notification>(dbContext), INotificationRepository;
