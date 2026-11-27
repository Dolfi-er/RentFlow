namespace Backend.DTOs;

public record AcceptInvite
{
    public string Token { get; set; } = null!;
}