using Microsoft.Extensions.Logging.Abstractions;

namespace Backend.Models;

public class Invite
{
    public string Token { get; set; } = null!;
    public Guid FaclityId { get; set; }
    public Guid OwnerId { get; set; }
}