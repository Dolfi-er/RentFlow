namespace SubscriptionsService.Services;

public interface ITokenAccessor
{
    Guid? GetUserId();
}