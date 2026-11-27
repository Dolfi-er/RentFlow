using System.ComponentModel.DataAnnotations;

namespace SubscriptionsService.DTOs.SubscriptionDTOs;

public class PostSubscriptionDTO
{
    public required Guid FacilityId { get; set; }
    public required DateTime ExpireDate { get; set; }
    public required int Price { get; set; }
}