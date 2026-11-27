using Backend.DTOs;
using Backend.Share;

namespace Backend.Services;

public interface IInviteService
{
    Task<Result<string>> CreateInvite(CreateInvite createInvite);
    Task<Result<bool>> AcceptInvite(AcceptInvite acceptInvite);
}