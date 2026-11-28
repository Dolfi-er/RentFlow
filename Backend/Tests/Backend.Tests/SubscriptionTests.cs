using System.Net;
using System.Net.Http.Json;
using SubscriptionsService.DTOs.SubscriptionDTOs;

namespace Backend.Tests;

public sealed class SubscriptionTestEnvironment : UserTestEnvironment
{
    protected override bool StartSubscriptions => true;
}

public sealed class SubscriptionTests(SubscriptionTestEnvironment environment)
    : IClassFixture<SubscriptionTestEnvironment>
{
    private const string Endpoint = "subsciptions/subscriptions";

    [Fact(DisplayName = "SUB-01: Создание подписки")]
    public async Task CreateReturnsSubscriptionId()
    {
        using var client = environment.CreateClient(out _);
        await AuthorizeAsync(client);
        await CreateAsync(client, NewSubscription());
    }

    [Fact(DisplayName = "SUB-02: Получение подписки по ID")]
    public async Task GetByIdReturnsSavedSubscription()
    {
        using var client = environment.CreateClient(out _);
        var userId = await AuthorizeAsync(client);
        var request = NewSubscription();
        var id = await CreateAsync(client, request);

        var subscription = await GetAsync<GetSubscriptionDTO>(client, $"{Endpoint}/{id}");
        AssertSubscription(subscription, id, userId, request.FacilityId, request.ExpireDate, request.Price);
    }

    [Fact(DisplayName = "SUB-03: Список подписок текущего пользователя из JWT")]
    public async Task GetByUserReturnsOnlySubscriptionsForUserFromJwt()
    {
        using var owner = environment.CreateClient(out _);
        using var otherUser = environment.CreateClient(out _);
        var userId = await AuthorizeAsync(owner);
        await AuthorizeAsync(otherUser);
        var request = NewSubscription();
        var id = await CreateAsync(owner, request);
        await CreateAsync(otherUser, request);

        var subscriptions = await GetAsync<GetSubscriptionDTO[]>(owner, Endpoint);
        AssertSubscription(Assert.Single(subscriptions), id, userId, request.FacilityId, request.ExpireDate, request.Price);
    }

    [Fact(DisplayName = "SUB-04: Продление подписки создаёт новую запись")]
    public async Task RenewCreatesSubscriptionWithLaterExpiration()
    {
        using var client = environment.CreateClient(out _);
        var userId = await AuthorizeAsync(client);
        var original = NewSubscription();
        var originalId = await CreateAsync(client, original);
        var request = new RenewSubscriptionDTO { ExpireDate = original.ExpireDate.AddDays(30), Price = 1500 };

        using var response = await client.PostAsJsonAsync($"{Endpoint}/{originalId}/renew", request);
        var renewedId = await ReadCreatedIdAsync(response);
        Assert.NotEqual(originalId, renewedId);

        var renewed = await GetAsync<GetSubscriptionDTO>(client, $"{Endpoint}/{renewedId}");
        AssertSubscription(renewed, renewedId, userId, original.FacilityId, request.ExpireDate, request.Price);
        var previous = await GetAsync<GetSubscriptionDTO>(client, $"{Endpoint}/{originalId}");
        AssertSubscription(previous, originalId, userId, original.FacilityId, original.ExpireDate, original.Price);
    }

    [Fact(DisplayName = "SUB-05: Продление без увеличения срока отклоняется")]
    public async Task RenewRejectsUnchangedExpiration()
    {
        using var client = environment.CreateClient(out _);
        await AuthorizeAsync(client);
        var original = NewSubscription();
        var id = await CreateAsync(client, original);

        using var response = await client.PostAsJsonAsync($"{Endpoint}/{id}/renew",
            new RenewSubscriptionDTO { ExpireDate = original.ExpireDate, Price = 1500 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var subscriptions = await GetAsync<GetSubscriptionDTO[]>(client, Endpoint);
        Assert.Equal(id, Assert.Single(subscriptions).Id);
    }

    private async Task<Guid> AuthorizeAsync(HttpClient client)
    {
        var registration = UserTests.NewRegistration(environment.RoleId);
        var id = await UserTests.RegisterAsync(client, registration);
        await UserTests.LoginAsync(client, registration, id);
        return id;
    }

    private static PostSubscriptionDTO NewSubscription() => new()
    {
        FacilityId = Guid.NewGuid(),
        ExpireDate = DateTime.UtcNow.Date.AddDays(30),
        Price = 1000
    };

    private static async Task<Guid> CreateAsync(HttpClient client, PostSubscriptionDTO request)
    {
        using var response = await client.PostAsJsonAsync(Endpoint, request);
        return await ReadCreatedIdAsync(response);
    }

    private static async Task<Guid> ReadCreatedIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = Assert.IsType<CreatedSubscription>(await response.Content.ReadFromJsonAsync<CreatedSubscription>());
        Assert.NotEqual(Guid.Empty, created.Id);
        return created.Id;
    }

    private static async Task<T> GetAsync<T>(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.IsType<T>(await response.Content.ReadFromJsonAsync<T>());
    }

    private static void AssertSubscription(GetSubscriptionDTO subscription, Guid id, Guid userId,
        Guid facilityId, DateTime expireDate, int price)
    {
        Assert.Equal(id, subscription.Id);
        Assert.Equal(userId, subscription.UserId);
        Assert.Equal(facilityId, subscription.FacilityId);
        Assert.Equal(expireDate, subscription.ExpireDate);
        Assert.Equal(price, subscription.Price);
    }

    private sealed record CreatedSubscription(Guid Id);
}
