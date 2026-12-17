using FacilityService.Models;
using FacilityService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Repositories;

public class AddressRepository(Context context) : IAddressRepository
{
    private IQueryable<AddressEntity> VisibleTo(Guid? userId, bool ownerOnly) =>
        context.Addresses.Where(a => a.Facility == null || (userId.HasValue &&
            (a.Facility.OwnerId == userId || (!ownerOnly && a.Facility.RenterId == userId))));

    public Task<AddressEntity?> GetByIdAsync(Guid addressId, Guid? userId) =>
        VisibleTo(userId, ownerOnly: false).AsNoTracking().FirstOrDefaultAsync(a => a.Id == addressId);

    public Task<List<AddressEntity>> GetAllAsync(Guid? userId) =>
        VisibleTo(userId, ownerOnly: false).AsNoTracking().ToListAsync();

    public async Task<Guid> CreateAsync(AddressEntity address)
    {
        await context.Addresses.AddAsync(address);
        return address.Id;
    }

    public async Task<bool> UpdateAsync(AddressEntity address, Guid? userId)
    {
        var existing = await VisibleTo(userId, ownerOnly: true).FirstOrDefaultAsync(a => a.Id == address.Id);
        if (existing == null) return false;
        context.Entry(existing).CurrentValues.SetValues(address);
        return true;
    }

    // Linked addresses are removed with their facility so document cleanup is not bypassed.
    public async Task<bool> RemoveAsync(Guid addressId) =>
        await context.Addresses.Where(a => a.Id == addressId && a.Facility == null).ExecuteDeleteAsync() > 0;

    public async Task<bool> SaveChangesAsync() => await context.SaveChangesAsync() > 0;
}
