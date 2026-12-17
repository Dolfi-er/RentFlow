using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Backend.Tests;

public sealed class DemoPaymentTestEnvironment : UserTestEnvironment
{
    private const string ConfirmationUrl = "https://example.test/checkout";
    private readonly ConcurrentDictionary<string, Guid> _paymentsByKey = new();
    private readonly ConcurrentDictionary<Guid, string> _statuses = new();
    private WebApplication? _provider;
    private int _failNextCreate;

    protected override bool StartSubscriptions => true;

    protected override async Task ConfigureSubscriptionsAsync(Dictionary<string, string> settings)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        _provider = builder.Build();
        _provider.MapPost("/v3/payments", CreatePaymentAsync);
        _provider.MapGet("/v3/payments/{id:guid}", (Guid id) =>
            _statuses.TryGetValue(id, out var status)
                ? Results.Ok(new { id, status, test = true })
                : Results.NotFound());
        await _provider.StartAsync();

        settings["DOTNET_ENVIRONMENT"] = "Testing";
        settings["YooKassa__ShopId"] = "demo-shop";
        settings["YooKassa__SecretKey"] = "test_local";
        settings["YooKassa__TestBaseUrl"] = _provider.Urls.Single() + "/v3/";
    }

    public void MarkSucceeded(Guid paymentId) => _statuses[paymentId] = "succeeded";

    public void FailNextCreate() => Interlocked.Exchange(ref _failNextCreate, 1);

    private async Task<IResult> CreatePaymentAsync(HttpRequest request)
    {
        if (Interlocked.Exchange(ref _failNextCreate, 0) == 1)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: request.HttpContext.RequestAborted);
        var payment = body.RootElement;
        var amount = payment.GetProperty("amount");
        var key = request.Headers["Idempotence-Key"].ToString();
        if (key.Length != 64 || amount.GetProperty("value").GetString() != "100.00" ||
            amount.GetProperty("currency").GetString() != "RUB" || !payment.GetProperty("capture").GetBoolean() ||
            payment.GetProperty("payment_method_data").GetProperty("type").GetString() != "bank_card" ||
            payment.GetProperty("confirmation").GetProperty("type").GetString() != "redirect")
            return Results.BadRequest();

        var id = _paymentsByKey.GetOrAdd(key, _ => Guid.NewGuid());
        var status = _statuses.GetOrAdd(id, "pending");
        return Results.Ok(new { id, status, test = true, confirmation = new { confirmation_url = ConfirmationUrl } });
    }

    public override async Task DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            if (_provider is not null)
            {
                await _provider.DisposeAsync();
                _provider = null;
            }
        }
    }
}
