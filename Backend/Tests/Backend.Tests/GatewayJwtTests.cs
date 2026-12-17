using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Backend.Tests;

public sealed class GatewayJwtTests(FacilityTestEnvironment environment) : IClassFixture<FacilityTestEnvironment>
{
    [Theory(DisplayName = "GW-02: Gateway отклоняет некорректный JWT")]
    [InlineData("signature")]
    [InlineData("expiration")]
    [InlineData("issuer")]
    [InlineData("audience")]
    public async Task InvalidAccessTokenCannotAuthorize(string invalidField)
    {
        using var client = environment.CreateClient(out _);
        var userId = await AuthorizeAsync(client);
        var path = $"users/user/{userId}";
        using var control = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, control.StatusCode);

        var key = invalidField == "signature"
            ? RandomNumberGenerator.GetBytes(32)
            : Encoding.UTF8.GetBytes(environment.JwtSecret);
        var now = DateTime.UtcNow;
        var expires = invalidField == "expiration" ? now.AddSeconds(-30) : now.AddMinutes(5);
        var token = new JwtSecurityToken(
            issuer: invalidField == "issuer" ? "test-invalid-issuer" : UserTestEnvironment.JwtIssuer,
            audience: invalidField == "audience" ? "test-invalid-audience" : UserTestEnvironment.JwtAudience,
            claims: [new Claim(ClaimTypes.NameIdentifier, userId.ToString())],
            notBefore: now.AddMinutes(-1),
            expires: expires,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "GW-03: Gateway игнорирует присланный клиентом X-User-Id")]
    public async Task UserIdHeaderCannotReplaceAuthenticatedIdentity()
    {
        using var owner = environment.CreateClient(out _);
        using var outsider = environment.CreateClient(out _);
        var ownerId = await AuthorizeAsync(owner);
        await AuthorizeAsync(outsider);
        var (facilityId, _, _) = await FacilityTests.CreateFacilityAsync(owner, "Объект для проверки JWT");
        var path = $"users/user/facilities/{facilityId}/ownership";

        using var control = await owner.GetAsync(path);
        Assert.True(await UserTests.ReadSuccessAsync<bool>(control));
        outsider.DefaultRequestHeaders.Add("X-User-Id", ownerId.ToString());
        using var spoofed = await outsider.GetAsync(path);
        Assert.False(await UserTests.ReadSuccessAsync<bool>(spoofed));

        outsider.DefaultRequestHeaders.Authorization = null;
        using var headerOnly = await outsider.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, headerOnly.StatusCode);
    }

    private async Task<Guid> AuthorizeAsync(HttpClient client)
    {
        var registration = UserTests.NewRegistration(environment.RoleId);
        var userId = await UserTests.RegisterAsync(client, registration);
        await UserTests.LoginAsync(client, registration, userId);
        return userId;
    }
}
