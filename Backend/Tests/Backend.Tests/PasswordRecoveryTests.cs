using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Backend.DTOs;
using Backend.Share;
using MimeKit;

namespace Backend.Tests;

public sealed class PasswordRecoveryTests(PasswordRecoveryTestEnvironment environment)
    : IClassFixture<PasswordRecoveryTestEnvironment>
{
    [Fact(DisplayName = "USER-06: Восстановление пароля по коду из письма")]
    public async Task PasswordResetRequiresValidSingleUseCode()
    {
        using var client = environment.CreateClient(out _);
        var registration = UserTests.NewRegistration(environment.RoleId);
        var id = await UserTests.RegisterAsync(client, registration);

        using var requested = await client.PostAsJsonAsync("users/auth/password/recovery",
            new RequestRecoveryDto { Email = registration.Email });
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var mail = await environment.ReceiveEmailAsync();
        Assert.Equal(registration.Email, Assert.Single(mail.To.Mailboxes).Address);
        var htmlBody = mail.HtmlBody;
        Assert.NotNull(htmlBody);
        var code = Regex.Match(htmlBody, @"class='code'>(\d{6})</div>").Groups[1].Value;
        Assert.NotEmpty(code);

        const string newPassword = "ResetCourse9!";
        var reset = new ResetPasswordDto { Email = registration.Email, Code = code, NewPassword = newPassword };
        await AssertRejectedAsync(client, reset with { Code = "000000" });
        using var updated = await client.PostAsJsonAsync("users/auth/password/reset", reset);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        await AssertRejectedAsync(client, reset);

        using var oldLogin = await client.PostAsJsonAsync("users/auth/login",
            new LoginDTO { Login = registration.Login, Password = registration.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        await UserTests.LoginAsync(client, registration with { Password = newPassword }, id);
    }

    private static async Task AssertRejectedAsync(HttpClient client, ResetPasswordDto request)
    {
        using var response = await client.PostAsJsonAsync("users/auth/password/reset", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ResetError>();
        Assert.Equal(ErrorCode.RecoveryCodeError, error?.Code);
    }

    private sealed record ResetError(ErrorCode Code);
}

public sealed class PasswordRecoveryTestEnvironment : UserTestEnvironment
{
    private readonly TcpListener _mail = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stopMail = new();
    private readonly string _redisName = $"course-redis-{Guid.NewGuid():N}";
    private Task<MimeMessage>? _message;
    private bool _redisStarted;
    private bool _disposed;

    protected override async Task ConfigureUserAsync(Dictionary<string, string> settings)
    {
        var redisPort = GetAvailablePort();
        await RunCommandAsync("docker", "run", "--rm", "-d", "--name", _redisName,
            "-p", $"127.0.0.1:{redisPort}:6379", "redis:7-alpine");
        _redisStarted = true;

        _mail.Start();
        _message = CaptureMailAsync(_stopMail.Token);
        settings["REDIS_HOST"] = "127.0.0.1";
        settings["REDIS_PORT"] = redisPort.ToString();
        settings["EmailSettings__Address"] = "recovery@example.test";
        settings["EmailSettings__SmtpHost"] = "127.0.0.1";
        settings["EmailSettings__SmtpPort"] = ((IPEndPoint)_mail.LocalEndpoint).Port.ToString();
        settings["EmailSettings__SmtpUseSsl"] = "false";
        settings["EmailSettings__SmtpAuthenticate"] = "false";
    }

    public Task<MimeMessage> ReceiveEmailAsync() => _message!.WaitAsync(TimeSpan.FromSeconds(10));

    public override async Task DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            await _stopMail.CancelAsync();
            if (_message is not null)
            {
                try { await _message; }
                catch (OperationCanceledException) { }
            }
        }
        finally
        {
            _mail.Stop();
            _stopMail.Dispose();
            try
            {
                if (_redisStarted)
                    await RunCommandAsync("docker", "stop", _redisName);
            }
            finally
            {
                await base.DisposeAsync();
            }
        }
    }

    private async Task<MimeMessage> CaptureMailAsync(CancellationToken cancellationToken)
    {
        using var client = await _mail.AcceptTcpClientAsync(cancellationToken);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)
            { NewLine = "\r\n", AutoFlush = true };
        await writer.WriteLineAsync("220 localhost");
        MimeMessage? message = null;
        while (await reader.ReadLineAsync(cancellationToken) is { } command)
        {
            switch (command.Split(' ', 2)[0].ToUpperInvariant())
            {
                case "EHLO":
                case "HELO":
                case "MAIL":
                case "RCPT":
                    await writer.WriteLineAsync("250 OK");
                    break;
                case "DATA":
                    await writer.WriteLineAsync("354 End with a dot on a line by itself");
                    var content = new StringBuilder();
                    while (await reader.ReadLineAsync(cancellationToken) is { } line && line != ".")
                        content.Append(line.StartsWith("..") ? line[1..] : line).Append("\r\n");
                    using (var mime = new MemoryStream(Encoding.UTF8.GetBytes(content.ToString())))
                        message = MimeMessage.Load(mime);
                    await writer.WriteLineAsync("250 Accepted");
                    break;
                case "QUIT":
                    await writer.WriteLineAsync("221 Closing connection");
                    return message ?? throw new InvalidOperationException("SMTP received no message.");
                default:
                    await writer.WriteLineAsync("502 Unsupported command");
                    break;
            }
        }
        return message ?? throw new InvalidOperationException("SMTP received no message.");
    }
}
