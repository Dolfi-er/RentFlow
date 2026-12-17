namespace SubscriptionsService.Models.Entities;

public sealed class DemoPaymentEntity
{
    public Guid PaymentId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
