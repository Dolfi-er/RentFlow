using Microsoft.EntityFrameworkCore;
using SubscriptionsService.Models;
using SubscriptionsService.Models.Entities;

namespace SubscriptionsService.Repositories;

public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly Context _context;

    public SubscriptionRepository(Context context)
    {
        _context = context;
    }

    public async Task<SubscriptionEntity?> GetByIdAsync(
        Guid subscriptionId,
        Guid userId)
    {
        return await _context.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == subscriptionId &&
                s.UserId == userId);
    }

    public async Task<List<SubscriptionEntity>> GetByUserAsync(
        Guid userId,
        Guid? facilityId = null,
        bool activeOnly = false)
    {
        IQueryable<SubscriptionEntity> query = _context.Subscriptions
            .AsNoTracking()
            .Where(s => s.UserId == userId);

        if (facilityId is not null)
            query = query.Where(s => s.FacilityId == facilityId);

        if (activeOnly)
            query = query.Where(s => s.ExpireDate > DateTime.UtcNow);

        return await query
            .OrderByDescending(s => s.PaymentDate)
            .ToListAsync();
    }

    public async Task<Guid> CreateAsync(SubscriptionEntity subscriptionEntity)
    {
        await _context.Subscriptions.AddAsync(subscriptionEntity);
        await _context.SaveChangesAsync();

        return subscriptionEntity.Id;
    }
}