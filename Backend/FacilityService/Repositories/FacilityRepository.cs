using FacilityService.Models;
using FacilityService.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Repositories;

public class FacilityRepository : IFacilityRepository
{
    private readonly Context _context;

    public FacilityRepository(Context context)
    {
        _context = context;
    }

    public async Task<FacilityEntity?> GetByIdAsync(Guid facilityId)
    {
        return await _context.Facilities.Include(f => f.Type)
                                        .Include(f => f.Applications)
                                        .Include(f => f.Address)
                                        .FirstOrDefaultAsync(a => a.Id == facilityId);
    }

    public Task<bool> IsOwnerAsync(Guid facilityId, Guid userId, CancellationToken cancellationToken) =>
        _context.Facilities.AnyAsync(facility => facility.Id == facilityId && facility.OwnerId == userId, cancellationToken);

    public Task<List<FacilityEntity>> GetAllAsync(Guid userId, bool ownerOnly)
    {
        IQueryable<FacilityEntity> query = _context.Facilities.Include(f => f.Type)
                                                              .Include(f => f.Applications)
                                                              .Include(f => f.Address)
                                                              .AsNoTracking();
        return query.Where(f => f.OwnerId == userId || (!ownerOnly && f.RenterId == userId)).ToListAsync();
    }

    public async Task<Guid> CreateAsync(FacilityEntity facilityEntity)
    {
        await _context.Facilities.AddAsync(facilityEntity);
        await _context.SaveChangesAsync();
        return facilityEntity.Id;
    }

    public async Task<bool> UpdateAsync(FacilityEntity facilityEntity)
    {
        FacilityEntity? facilityEntityFound = await _context.Facilities.FirstOrDefaultAsync(a => a.Id == facilityEntity.Id);
        if (facilityEntityFound == null) return false;

        _context.Facilities.Entry(facilityEntityFound).CurrentValues.SetValues(facilityEntity);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task RemoveAsync(Guid facilityId)
    {
        FacilityEntity? facilityEntity = await _context.Facilities.FirstOrDefaultAsync(a => a.Id == facilityId);

        if (facilityEntity is null) return;

        _context.Facilities.Remove(facilityEntity);
        if (facilityEntity.Address is not null)
            _context.Addresses.Remove(facilityEntity.Address);
    }

    public async Task RemoveApplications(FacilityEntity facilityEntity)
    {
        _context.Applications.RemoveRange(facilityEntity.Applications);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}
