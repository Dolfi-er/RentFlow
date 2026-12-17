using FacilityService.Models.Entities;

namespace FacilityService.Repositories;

public interface IAddressRepository
{
    Task<Guid> CreateAsync(AddressEntity addressEntity);
    Task<List<AddressEntity>> GetAllAsync(Guid? userId);
    Task<AddressEntity?> GetByIdAsync(Guid addressId, Guid? userId);
    Task<bool> RemoveAsync(Guid addressId);
    Task<bool> UpdateAsync(AddressEntity addressEntity, Guid? userId);
    Task<bool> SaveChangesAsync();
}
