using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SubscriptionsService.Services;

public sealed class YooKassaDemoClient(HttpClient http, IConfiguration configuration)
{
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(configuration["YooKassa:ShopId"]) &&
        configuration["YooKassa:SecretKey"]?.StartsWith("test_", StringComparison.Ordinal) == true;

    public Task<YooKassaPayment?> CreateAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "payments")
        {
            Content = JsonContent.Create(new
            {
                amount = new { value = "200.00", currency = "RUB" },
                capture = true,
                payment_method_data = new { type = "bank_card" },
                confirmation = new
                {
                    type = "redirect",
                    return_url = configuration["YooKassa:ReturnUrl"] ?? "http://localhost:5054/"
                },
                description = "Ключник"
            })
        };
        request.Headers.Add("Idempotence-Key", idempotencyKey);
        return SendAsync(request, cancellationToken);
    }

    public Task<YooKassaPayment?> GetAsync(Guid paymentId, CancellationToken cancellationToken) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Get, $"payments/{paymentId:D}"), cancellationToken);

    private async Task<YooKassaPayment?> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            var credentials = $"{configuration["YooKassa:ShopId"]}:{configuration["YooKassa:SecretKey"]}";
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials)));
            using var response = await http.SendAsync(request, cancellationToken);
            if (request.Method == HttpMethod.Get && response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            var payment = await response.Content.ReadFromJsonAsync<YooKassaPayment>(cancellationToken);
            if (payment is not { Test: true } || payment.Id == Guid.Empty || string.IsNullOrWhiteSpace(payment.Status))
                throw new JsonException("Expected a test payment from YooKassa.");
            return payment;
        }
    }
}

public sealed record YooKassaPayment(Guid Id, string Status, bool Test, YooKassaConfirmation? Confirmation);

public sealed record YooKassaConfirmation(
    [property: JsonPropertyName("confirmation_url")] string? Url);
