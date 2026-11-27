using SubscriptionsService.DTOs.SubscriptionDTOs;

namespace SubscriptionsService.Services;

public interface IMySubscriptionService
{
    Task<Guid> CreateAsync(PostSubscriptionDTO postSubscriptionDTO, Guid userId);

    Task<List<GetSubscriptionDTO>> GetByUserAsync(
        Guid userId,
        Guid? facilityId = null,
        bool activeOnly = false);

    Task<GetSubscriptionDTO?> GetByIdAsync(Guid subscriptionId, Guid userId);

    Task<Guid?> RenewAsync(
        Guid subscriptionId,
        Guid userId,
        RenewSubscriptionDTO renewSubscriptionDTO);
}