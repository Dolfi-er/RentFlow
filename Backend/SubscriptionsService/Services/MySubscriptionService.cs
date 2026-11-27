using SubscriptionsService.DTOs.SubscriptionDTOs;
using SubscriptionsService.Extensions;
using SubscriptionsService.Models.Entities;
using SubscriptionsService.Repositories;

namespace SubscriptionsService.Services;

public class MySubscriptionService : IMySubscriptionService
{
    private readonly ISubscriptionRepository _subscriptionRepository;

    public MySubscriptionService(ISubscriptionRepository subscriptionRepository)
    {
        _subscriptionRepository = subscriptionRepository;
    }

    public async Task<GetSubscriptionDTO?> GetByIdAsync(
        Guid subscriptionId,
        Guid userId)
    {
        SubscriptionEntity? subscriptionEntity =
            await _subscriptionRepository.GetByIdAsync(subscriptionId, userId);

        if (subscriptionEntity is null) return null;

        return subscriptionEntity.ToDTO();
    }

    public async Task<List<GetSubscriptionDTO>> GetByUserAsync(
        Guid userId,
        Guid? facilityId = null,
        bool activeOnly = false)
    {
        return (await _subscriptionRepository.GetByUserAsync(
                userId, facilityId, activeOnly))
            .Select(s => s.ToDTO())
            .ToList();
    }

    public async Task<Guid> CreateAsync(
        PostSubscriptionDTO postSubscriptionDTO,
        Guid userId)
    {
        ValidateSubscription(postSubscriptionDTO.FacilityId,
            postSubscriptionDTO.ExpireDate,
            postSubscriptionDTO.Price);

        SubscriptionEntity subscriptionEntity =
            postSubscriptionDTO.ToEntity(userId);

        return await _subscriptionRepository.CreateAsync(subscriptionEntity);
    }

    public async Task<Guid?> RenewAsync(
        Guid subscriptionId,
        Guid userId,
        RenewSubscriptionDTO renewSubscriptionDTO)
    {
        SubscriptionEntity? previousSubscription =
            await _subscriptionRepository.GetByIdAsync(subscriptionId, userId);

        if (previousSubscription is null) return null;

        if (renewSubscriptionDTO.Price < 0)
            throw new ArgumentException("Цена не может быть отрицательной.");

        DateTime minExpireDate = previousSubscription.ExpireDate > DateTime.UtcNow
            ? previousSubscription.ExpireDate
            : DateTime.UtcNow;

        if (renewSubscriptionDTO.ExpireDate <= minExpireDate)
            throw new ArgumentException(
                "Дата окончания новой подписки должна быть позже даты окончания предыдущей.");

        SubscriptionEntity newSubscription =
            renewSubscriptionDTO.ToRenewalEntity(previousSubscription);

        return await _subscriptionRepository.CreateAsync(newSubscription);
    }

    private static void ValidateSubscription(
        Guid facilityId,
        DateTime expireDate,
        int price)
    {
        if (facilityId == Guid.Empty)
            throw new ArgumentException("FacilityId не может быть пустым.");

        if (expireDate <= DateTime.UtcNow)
            throw new ArgumentException("Дата окончания подписки должна быть в будущем.");

        if (price < 0)
            throw new ArgumentException("Цена не может быть отрицательной.");
    }
}