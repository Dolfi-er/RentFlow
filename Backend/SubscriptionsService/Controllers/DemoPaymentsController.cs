using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SubscriptionsService.Models;
using SubscriptionsService.Services;

namespace SubscriptionsService.Controllers;

[ApiController]
[Route("demo/payments")]
public sealed class DemoPaymentsController(Context database, ITokenAccessor tokens, YooKassaDemoClient yooKassa)
    : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromHeader(Name = "Idempotency-Key")] Guid? requestId, CancellationToken cancellationToken)
    {
        if (tokens.GetUserId() is not Guid userId) return Unauthorized();
        if (!yooKassa.IsConfigured) return PaymentUnavailable();

        var operationId = requestId ?? Guid.NewGuid();
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId:N}:{operationId:N}")));
        YooKassaPayment? payment;
        try
        {
            payment = await yooKassa.CreateAsync(key, cancellationToken);
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            return ProviderError();
        }

        if (payment is null) return ProviderError();
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "DemoPayments" ("PaymentId", "UserId", "CreatedAtUtc")
            VALUES ({payment.Id}, {userId}, {DateTime.UtcNow})
            ON CONFLICT ("PaymentId") DO NOTHING
            """, cancellationToken);

        return StatusCode(StatusCodes.Status201Created,
            new { paymentId = payment.Id, payment.Status, confirmationUrl = payment.Confirmation?.Url });
    }

    [HttpGet("{paymentId:guid}")]
    public async Task<IActionResult> GetAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        if (tokens.GetUserId() is not Guid userId) return Unauthorized();
        if (!await database.DemoPayments.AnyAsync(
                payment => payment.PaymentId == paymentId && payment.UserId == userId, cancellationToken))
            return NotFound();
        if (!yooKassa.IsConfigured) return PaymentUnavailable();

        try
        {
            var payment = await yooKassa.GetAsync(paymentId, cancellationToken);
            return payment is null ? NotFound() : Ok(new { paymentId = payment.Id, payment.Status });
        }
        catch (Exception exception) when (IsProviderFailure(exception, cancellationToken))
        {
            return ProviderError();
        }
    }

    [HttpDelete("{paymentId:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        if (tokens.GetUserId() is not Guid userId) return Unauthorized();
        var removed = await database.DemoPayments
            .Where(payment => payment.PaymentId == paymentId && payment.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        return removed == 0 ? NotFound() : NoContent();
    }

    private ObjectResult PaymentUnavailable() => Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "Тестовый магазин ЮKassa не настроен.");

    private ObjectResult ProviderError() => Problem(statusCode: StatusCodes.Status502BadGateway,
        title: "ЮKassa не вернула данные тестового платежа.");

    private static bool IsProviderFailure(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException or JsonException ||
        exception is OperationCanceledException && !cancellationToken.IsCancellationRequested;
}
