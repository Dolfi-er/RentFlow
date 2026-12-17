using FacilityService.DTOs.AddressDTOs;
using FacilityService.Extensions.ExtensionsDTO;
using FacilityService.Models.Entities;
using FacilityService.Repositories;

namespace FacilityService.Services;

public class AddressService : IAddressService
{
    private readonly IAddressRepository _addressRepository;

    public AddressService(IAddressRepository addressRepository)
    {
        _addressRepository = addressRepository;
    }

    public async Task<GetAddressDTO?> GetByIdAsync(Guid addressId, Guid? userId)
    {
        AddressEntity? addressEntity = await _addressRepository.GetByIdAsync(addressId, userId);
        if (addressEntity is null) return null;
        return addressEntity.ToDTO();
    }

    public async Task<List<GetAddressDTO>> GetAllAsync(Guid? userId)
    {
        return (await _addressRepository.GetAllAsync(userId)).Select(a => a.ToDTO()).ToList();
    }

    public async Task<Guid> CreateAsync(PostAddressDTO postAddressDTO)
    {
        Guid id = await _addressRepository.CreateAsync(postAddressDTO.ToEntity());
        await _addressRepository.SaveChangesAsync();
        return id;
    }

    public async Task<bool> UpdateAsync(Guid updateAddressId, PutAddressDTO putAddressDTO, Guid? userId)
    {
        bool isSuccessful = await _addressRepository.UpdateAsync(putAddressDTO.ToEntity(updateAddressId), userId);
        if (isSuccessful) await _addressRepository.SaveChangesAsync();
        return isSuccessful;
    }

    public Task<bool> RemoveAsync(Guid addressId) => _addressRepository.RemoveAsync(addressId);
}