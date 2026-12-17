using FacilityService.DTOs.AddressDTOs;

namespace FacilityService.Services;

public interface IAddressService
{
    Task<Guid> CreateAsync(PostAddressDTO postAddressDTO);
    Task<List<GetAddressDTO>> GetAllAsync(Guid? userId);
    Task<GetAddressDTO?> GetByIdAsync(Guid addressId, Guid? userId);
    Task<bool> RemoveAsync(Guid addressId);
    Task<bool> UpdateAsync(Guid updateAddressId, PutAddressDTO putAddressDTO, Guid? userId);
}
