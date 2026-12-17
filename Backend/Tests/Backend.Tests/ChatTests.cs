extern alias ChatApi;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ChatApi::Backend.DTOs;
using Microsoft.AspNetCore.SignalR.Client;

namespace Backend.Tests;

public sealed class ChatTestEnvironment : UserTestEnvironment
{
    protected override bool StartChat => true;
}

public sealed class ChatTests(ChatTestEnvironment environment) : IClassFixture<ChatTestEnvironment>
{
    private const string Dialogues = "chats/dialogue";
    private const string Messages = "chats/messages";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new ChatApi::ObjectIdConverter() }
    };

    [Fact(DisplayName = "CHAT-01: Создание чата и получение по ID")]
    public async Task ParticipantsCanReadCreatedChat()
    {
        using var first = environment.CreateClient(out _);
        using var second = environment.CreateClient(out _);
        var chat = await CreateChatAsync(first, await AuthorizeAsync(first), await AuthorizeAsync(second), Guid.NewGuid(), "Диалог");

        foreach (var client in new[] { first, second })
        {
            var result = await ReadChatAsync(client, chat);
            Assert.Equal(chat, result.ChatId);
            Assert.Empty(result.Messages);
        }
    }

    [Fact(DisplayName = "CHAT-02: Список чатов фильтруется по участнику и объекту")]
    public async Task ListsFilterByParticipantAndFacility()
    {
        using var first = environment.CreateClient(out _);
        using var second = environment.CreateClient(out _);
        using var third = environment.CreateClient(out _);
        var firstId = await AuthorizeAsync(first);
        var secondId = await AuthorizeAsync(second);
        var thirdId = await AuthorizeAsync(third);
        var facility = Guid.NewGuid();
        var matching = await CreateChatAsync(first, firstId, secondId, facility, "По объекту");
        var other = await CreateChatAsync(first, firstId, secondId, Guid.NewGuid(), "Другой объект");
        var unrelated = await CreateChatAsync(second, secondId, thirdId, facility, "Другие участники");

        var all = await ReadAsync<GetChat[]>(first, $"{Dialogues}/all");
        Assert.Equal(new[] { matching, other }.Order(), all.Select(item => item.Id).Order());
        var filtered = Assert.Single(await ReadAsync<GetChat[]>(first, $"{Dialogues}/all/{facility}"));
        Assert.Equal((matching, "По объекту"), (filtered.Id, filtered.Name));
        using var unavailable = await first.GetAsync($"{Dialogues}/{unrelated}");
        AssertStatus(HttpStatusCode.NotFound, unavailable);
    }

    [Fact(DisplayName = "CHAT-03: Создание, чтение, редактирование и удаление сообщения")]
    public async Task MessageLifecycle()
    {
        using var sender = environment.CreateClient(out _);
        using var recipient = environment.CreateClient(out _);
        var chat = await CreateChatAsync(sender, await AuthorizeAsync(sender), await AuthorizeAsync(recipient), Guid.NewGuid(), "Переписка");

        var messageId = await SendMessageAsync(sender, chat, "Исходный текст");
        var fromSender = Assert.Single((await ReadChatAsync(sender, chat)).Messages);
        var fromRecipient = Assert.Single((await ReadChatAsync(recipient, chat)).Messages);
        Assert.Equal((messageId, "Исходный текст", "Отправлено", true),
            (fromSender.MessageId, fromSender.Message, fromSender.Status, fromSender.IsSender));
        Assert.Equal((messageId, "Исходный текст", false), (fromRecipient.MessageId, fromRecipient.Message, fromRecipient.IsSender));

        var edit = new PutMessage { Id = messageId, Text = "Исправленный текст" };
        using var otherEdit = await recipient.PutAsJsonAsync(Messages, edit);
        AssertStatus(HttpStatusCode.NotFound, otherEdit);
        using var otherDelete = await recipient.DeleteAsync($"{Messages}/{messageId}");
        AssertStatus(HttpStatusCode.NotFound, otherDelete);
        Assert.Equal("Исходный текст", Assert.Single((await ReadChatAsync(recipient, chat)).Messages).Message);

        using var update = await sender.PutAsJsonAsync(Messages, edit);
        AssertStatus(HttpStatusCode.OK, update);
        Assert.True(await ReadValueAsync<bool>(update));
        var edited = Assert.Single((await ReadChatAsync(recipient, chat)).Messages);
        Assert.Equal((messageId, "Исправленный текст"), (edited.MessageId, edited.Message));

        using var delete = await sender.DeleteAsync($"{Messages}/{messageId}");
        AssertStatus(HttpStatusCode.NoContent, delete);
        Assert.Empty((await ReadChatAsync(sender, chat)).Messages);
        Assert.Empty((await ReadChatAsync(recipient, chat)).Messages);
    }

    [Fact(DisplayName = "CHAT-04: Вложение сообщения можно скачать через Gateway")]
    public async Task MessageAttachmentCanBeDownloaded()
    {
        using var sender = environment.CreateClient(out _);
        using var recipient = environment.CreateClient(out _);
        var chat = await CreateChatAsync(sender, await AuthorizeAsync(sender), await AuthorizeAsync(recipient), Guid.NewGuid(), "Вложения");
        var bytes = "Chat attachment"u8.ToArray();
        var messageId = await SendMessageAsync(sender, chat, "Файл", bytes);
        var message = Assert.Single((await ReadChatAsync(recipient, chat)).Messages);
        Assert.Equal(messageId, message.MessageId);
        var attachment = Assert.Single(message.Applications);
        using var response = await recipient.GetAsync($"chats/file/download/{attachment.DocumentId}");
        AssertStatus(HttpStatusCode.OK, response);
        Assert.Equal(bytes, await response.Content.ReadAsByteArrayAsync());
        Assert.Equal("message.txt", response.Content.Headers.ContentDisposition?.FileNameStar);
    }

    [Fact(DisplayName = "CHAT-05: Участник получает сообщение через SignalR")]
    public async Task RecipientReceivesMessageThroughGateway()
    {
        using var sender = environment.CreateClient(out _);
        using var recipient = environment.CreateClient(out _);
        var chat = await CreateChatAsync(sender, await AuthorizeAsync(sender),
            await AuthorizeAsync(recipient), Guid.NewGuid(), "Уведомления");
        var token = recipient.DefaultRequestHeaders.Authorization!.Parameter;
        await using var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(recipient.BaseAddress!, "chats/chatHub"), options =>
            {
                options.AccessTokenProvider = () => Task.FromResult(token);
            })
            .Build();
        var received = new TaskCompletionSource<GetMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = connection.On<GetMessage>("ReceiveMessage", message => received.TrySetResult(message));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await connection.StartAsync(timeout.Token);
        await connection.InvokeAsync("JoinChat", chat, timeout.Token);

        const string text = "Новое сообщение";
        var id = await SendMessageAsync(sender, chat, text);
        var message = await received.Task.WaitAsync(timeout.Token);
        Assert.Equal((id, chat, text), (message.Id, message.ChatId, message.Text));
    }

    private async Task<Guid> AuthorizeAsync(HttpClient client)
    {
        var registration = UserTests.NewRegistration(environment.RoleId);
        var userId = await UserTests.RegisterAsync(client, registration);
        await UserTests.LoginAsync(client, registration, userId);
        return userId;
    }

    private static async Task<Guid> CreateChatAsync(HttpClient client, Guid first, Guid second, Guid facility, string name)
    {
        using var response = await client.PostAsJsonAsync(Dialogues,
            new PostChat { Name = name, FacilityId = facility, User1Id = first, User2Id = second });
        return await ReadCreatedIdAsync(response);
    }

    private static async Task<Guid> SendMessageAsync(HttpClient client, Guid chat, string message, byte[]? attachment = null)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(chat.ToString()), "ChatId");
        form.Add(new StringContent(message), "Text");
        if (attachment is not null)
            form.Add(new ByteArrayContent(attachment), "Files", "message.txt");
        using var response = await client.PostAsync(Messages, form);
        return await ReadCreatedIdAsync(response);
    }

    private static async Task<Guid> ReadCreatedIdAsync(HttpResponseMessage response)
    {
        AssertStatus(HttpStatusCode.Created, response);
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        Assert.NotEqual(Guid.Empty, id);
        return id;
    }

    private static Task<GetExtendedChat> ReadChatAsync(HttpClient client, Guid id) =>
        ReadAsync<GetExtendedChat>(client, $"{Dialogues}/{id}");

    private static async Task<T> ReadAsync<T>(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        AssertStatus(HttpStatusCode.OK, response);
        return await ReadValueAsync<T>(response);
    }

    private static async Task<T> ReadValueAsync<T>(HttpResponseMessage response)
    {
        var result = Assert.IsType<ChatResult<T>>(await response.Content.ReadFromJsonAsync<ChatResult<T>>(JsonOptions));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Value);
        return result.Value;
    }

    private static void AssertStatus(HttpStatusCode expected, HttpResponseMessage response) =>
        Assert.True(response.StatusCode == expected,
            $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.AbsolutePath}: " +
            $"expected HTTP {(int)expected}, received HTTP {(int)response.StatusCode}.");

    private sealed record ChatResult<T>(bool IsSuccess, T? Value, string? ErrorMessage);
}
