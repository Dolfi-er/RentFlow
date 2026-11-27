using Backend.Models;

namespace Backend.Repositories;

public interface IInviteRepository
{
    Task<bool> SaveInvite(string token, Invite invite);
    Task<Invite?> GetInvite(string token);
    Task<bool> DeleteInvite(string token);
}