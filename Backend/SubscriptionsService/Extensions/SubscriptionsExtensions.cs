using SubscriptionsService.DTOs.SubscriptionDTOs;
using SubscriptionsService.Models.Entities;

namespace SubscriptionsService.Extensions;

public static class SubscriptionsExtensions
{
    public static GetSubscriptionDTO ToDTO(this SubscriptionEntity subscriptionEntity)
    {
        return new GetSubscriptionDTO()
        {
            Id = subscriptionEntity.Id,
            FacilityId = subscriptionEntity.FacilityId,
            UserId = subscriptionEntity.UserId,
            PaymentDate = subscriptionEntity.PaymentDate,
            ExpireDate = subscriptionEntity.ExpireDate,
            Price = subscriptionEntity.Price
        };
    }

    public static SubscriptionEntity ToEntity(
        this PostSubscriptionDTO postSubscriptionDTO,
        Guid userId)
    {
        return new SubscriptionEntity()
        {
            Id = Guid.NewGuid(),
            FacilityId = postSubscriptionDTO.FacilityId,
            UserId = userId,
            PaymentDate = DateTime.UtcNow,
            ExpireDate = postSubscriptionDTO.ExpireDate,
            Price = postSubscriptionDTO.Price
        };
    }

    public static SubscriptionEntity ToRenewalEntity(
        this RenewSubscriptionDTO renewSubscriptionDTO,
        SubscriptionEntity previousSubscription)
    {
        return new SubscriptionEntity()
        {
            Id = Guid.NewGuid(),
            FacilityId = previousSubscription.FacilityId,
            UserId = previousSubscription.UserId,
            PaymentDate = DateTime.UtcNow,
            ExpireDate = renewSubscriptionDTO.ExpireDate,
            Price = renewSubscriptionDTO.Price
        };
    }
}