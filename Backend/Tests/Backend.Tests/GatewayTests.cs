using System.Net;
using Xunit;

namespace Backend.Tests;

public sealed class GatewayRateLimitEnvironment : UserTestEnvironment
{
    protected override int GatewayRequestLimit => 100;
}

public sealed class GatewayTests(GatewayRateLimitEnvironment environment)
    : IClassFixture<GatewayRateLimitEnvironment>
{
    [Fact(DisplayName = "GW-01: Gateway возвращает HTTP 429 при превышении лимита")]
    public async Task RequestsBeyondIpLimitAreRejected()
    {
        using var client = environment.CreateClient(out _);
        var path = $"users/user/{Guid.NewGuid()}";
        using var first = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);

        var requests = Enumerable.Range(0, 100).Select(async _ =>
        {
            using var response = await client.GetAsync(path);
            return response.StatusCode;
        });
        var statuses = await Task.WhenAll(requests);
        Assert.Equal(99, statuses.Count(status => status == HttpStatusCode.Unauthorized));
        Assert.Single(statuses, status => status == HttpStatusCode.TooManyRequests);
    }
}
