using SubscriptionsService.Models.Entities;

namespace SubscriptionsService.Repositories;

public interface ISubscriptionRepository
{
    Task<Guid> CreateAsync(SubscriptionEntity subscriptionEntity);

    Task<SubscriptionEntity?> GetByIdAsync(Guid subscriptionId, Guid userId);

    Task<List<SubscriptionEntity>> GetByUserAsync(
        Guid userId,
        Guid? facilityId = null,
        bool activeOnly = false);
}