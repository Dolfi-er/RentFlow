using System.Text.Json;
using Backend.Models;
using StackExchange.Redis;

namespace Backend.Repositories;

public class InviteRepository : IInviteRepository
{
    private readonly IDatabase _db;
    public InviteRepository(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    public async Task<bool> DeleteInvite(string token)
    {
        var key = GetKey(token);
        return await _db.KeyDeleteAsync(key);
    }

    public async Task<Invite?> GetInvite(string token)
    {
        var key = GetKey(token);
        var value =await _db.StringGetAsync(key);
        if(value.IsNullOrEmpty) return null;
        return JsonSerializer.Deserialize<Invite>(value.ToString());
    }

    public async Task<bool> SaveInvite(string token, Invite invite)
    {
        var key = GetKey(token);
        var value =JsonSerializer.Serialize(invite);
        return await _db.StringSetAsync(key, value, TimeSpan.FromHours(24));
    }

    private string GetKey(string token) => $"invite:{token}";
    
}
