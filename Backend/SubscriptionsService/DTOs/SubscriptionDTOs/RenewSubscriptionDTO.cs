using System.ComponentModel.DataAnnotations;

namespace SubscriptionsService.DTOs.SubscriptionDTOs;

public class RenewSubscriptionDTO
{
    public required DateTime ExpireDate { get; set; }
    public required int Price { get; set; }
}