namespace SubscriptionsService.DTOs.SubscriptionDTOs;

public class GetSubscriptionDTO
{
    public required Guid Id { get; set; }
    public required Guid FacilityId { get; set; }
    public required Guid UserId { get; set; }
    public required DateTime PaymentDate { get; set; }
    public required DateTime ExpireDate { get; set; }
    public required int Price { get; set; }
}