using System.Net;
using System.Net.Http.Json;

namespace Backend.Tests;

public sealed class DemoPaymentTests(DemoPaymentTestEnvironment environment)
    : IClassFixture<DemoPaymentTestEnvironment>
{
    private const string Endpoint = "subsciptions/demo/payments";

    [Fact(DisplayName = "PAY-01: Создание платежа, проверка статуса и удаление записи")]
    public async Task PaymentLifecycle()
    {
        using var client = await CreateAuthorizedClientAsync();
        var payment = await CreatePaymentAsync(client);
        Assert.Equal("pending", payment.Status);
        Assert.Equal("https://example.test/checkout", payment.ConfirmationUrl);

        var path = $"{Endpoint}/{payment.PaymentId}";
        Assert.Equal("pending", (await ReadPaymentAsync(client, path)).Status);
        environment.MarkSucceeded(payment.PaymentId);
        var updated = await ReadPaymentAsync(client, path);
        Assert.Equal((payment.PaymentId, "succeeded"), (updated.PaymentId, updated.Status));

        using var deletion = await client.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
        using var readDeleted = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, readDeleted.StatusCode);
    }

    [Fact(DisplayName = "PAY-02: Повтор запроса с тем же ключом возвращает тот же платёж")]
    public async Task ReusingIdempotencyKeyReturnsSamePayment()
    {
        using var client = await CreateAuthorizedClientAsync();
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());

        var first = await CreatePaymentAsync(client);
        var retry = await CreatePaymentAsync(client);
        Assert.Equal(first.PaymentId, retry.PaymentId);

        client.DefaultRequestHeaders.Remove("Idempotency-Key");
        Assert.NotEqual(first.PaymentId, (await CreatePaymentAsync(client)).PaymentId);
    }

    [Fact(DisplayName = "PAY-03: Чтение и удаление доступны владельцу платежа")]
    public async Task PaymentIsPrivateToItsOwner()
    {
        using var guest = environment.CreateClient(out _);
        using var deniedCreate = await guest.PostAsync(Endpoint, null);
        Assert.Equal(HttpStatusCode.Unauthorized, deniedCreate.StatusCode);

        using var owner = await CreateAuthorizedClientAsync();
        using var outsider = await CreateAuthorizedClientAsync();
        var payment = await CreatePaymentAsync(owner);
        var path = $"{Endpoint}/{payment.PaymentId}";

        using var deniedRead = await outsider.GetAsync(path);
        using var deniedDelete = await outsider.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, deniedRead.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deniedDelete.StatusCode);
        Assert.Equal(payment.PaymentId, (await ReadPaymentAsync(owner, path)).PaymentId);
    }

    [Fact(DisplayName = "PAY-04: При недоступности ЮKassa шлюз возвращает HTTP 502")]
    public async Task ProviderFailureReturnsBadGateway()
    {
        using var client = await CreateAuthorizedClientAsync();
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());
        environment.FailNextCreate();

        using var failed = await client.PostAsync(Endpoint, null);
        Assert.Equal(HttpStatusCode.BadGateway, failed.StatusCode);
        Assert.Equal("pending", (await CreatePaymentAsync(client)).Status);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync()
    {
        var client = environment.CreateClient(out _);
        try
        {
            var registration = UserTests.NewRegistration(environment.RoleId);
            var id = await UserTests.RegisterAsync(client, registration);
            await UserTests.LoginAsync(client, registration, id);
            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private static async Task<Payment> CreatePaymentAsync(HttpClient client)
    {
        using var response = await client.PostAsync(Endpoint, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payment = Assert.IsType<Payment>(await response.Content.ReadFromJsonAsync<Payment>());
        Assert.NotEqual(Guid.Empty, payment.PaymentId);
        return payment;
    }

    private static async Task<Payment> ReadPaymentAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.IsType<Payment>(await response.Content.ReadFromJsonAsync<Payment>());
    }

    private sealed record Payment(Guid PaymentId, string Status, string? ConfirmationUrl);
}
