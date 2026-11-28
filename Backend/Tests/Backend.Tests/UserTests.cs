using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Backend.DTOs;
using Backend.Share;

namespace Backend.Tests;

public sealed class UserTests(UserTestEnvironment environment) : IClassFixture<UserTestEnvironment>
{
    private const string Auth = "users/auth";
    private const string User = "users/user";

    [Fact(DisplayName = "USER-01: Регистрация, вход, refresh, чтение и обновление профиля, выход")]
    public async Task UserLifecycle()
    {
        using var client = environment.CreateClient(out var cookies);
        var registration = NewRegistration();
        var id = await RegisterAsync(client, registration);
        var profileUrl = $"{User}/{id}";

        var login = await LoginAsync(client, registration, id);
        var originalRefreshCookie = Assert.Single(cookies.GetCookies(client.BaseAddress!));
        Assert.Equal(login.CookieName, originalRefreshCookie.Name);
        Assert.True(originalRefreshCookie.HttpOnly);
        Assert.False(string.IsNullOrWhiteSpace(originalRefreshCookie.Value));

        using var refresh = await client.PostAsync($"{Auth}/refresh", null);
        var tokens = await ReadSuccessAsync<ChangeTokenDTO>(refresh);
        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var rotatedRefreshCookie = Assert.Single(cookies.GetCookies(client.BaseAddress!));
        Assert.Equal(login.CookieName, rotatedRefreshCookie.Name);
        Assert.NotEqual(originalRefreshCookie.Value, rotatedRefreshCookie.Value);

        using var beforeUpdate = await client.GetAsync(profileUrl);
        var original = await ReadSuccessAsync<GetUser>(beforeUpdate);
        Assert.Equal(new GetUser
        {
            Id = id,
            Login = registration.Login,
            Email = registration.Email,
            Name = registration.Name,
            Surname = registration.Surname,
            Patronymic = registration.Patronymic,
            PhoneNumber = registration.PhoneNumber,
            CardNumber = registration.CardNumber
        }, original);

        var change = new PutUserInfo
        {
            Id = id,
            Name = "Пётр",
            Surname = "Петров",
            Patronymic = "Иванович",
            PhoneNumber = "+79990000002",
            CardNumber = "2222222222222222"
        };
        using var update = await client.PutAsJsonAsync(User, change);
        Assert.True(await ReadSuccessAsync<bool>(update));
        using var afterUpdate = await client.GetAsync(profileUrl);
        Assert.Equal(original with
        {
            Name = change.Name,
            Surname = change.Surname,
            Patronymic = change.Patronymic,
            PhoneNumber = change.PhoneNumber,
            CardNumber = change.CardNumber
        }, await ReadSuccessAsync<GetUser>(afterUpdate));

        using var logout = await client.PostAsync($"{Auth}/logout", null);
        Assert.True(await ReadSuccessAsync<bool>(logout));
        Assert.Empty(cookies.GetCookies(client.BaseAddress!));
        using var refreshAfterLogout = await client.PostAsync($"{Auth}/refresh", null);
        await AssertErrorAsync(refreshAfterLogout, HttpStatusCode.NotFound, ErrorCode.NotFoundToken);
    }

    [Fact(DisplayName = "USER-02: Регистрация с несовпадающими паролями отклоняется")]
    public async Task RegistrationRejectsMismatchedPasswords()
    {
        using var client = environment.CreateClient(out _);
        var registration = NewRegistration() with { RepeatPassword = "AnotherPass2!" };
        using var response = await client.PostAsJsonAsync($"{Auth}/registr", registration);
        await AssertErrorAsync(response, HttpStatusCode.BadRequest, ErrorCode.PasswordMatch);
    }

    [Fact(DisplayName = "USER-03: Вход с неверным паролем отклоняется")]
    public async Task LoginRejectsWrongPassword()
    {
        using var client = environment.CreateClient(out var cookies);
        var registration = NewRegistration();
        await RegisterAsync(client, registration);

        using var response = await client.PostAsJsonAsync($"{Auth}/login", new LoginDTO
        {
            Login = registration.Login,
            Password = "WrongPassword2!"
        });
        await AssertErrorAsync(response, HttpStatusCode.Unauthorized, ErrorCode.WrongPassword);
        Assert.Empty(cookies.GetCookies(client.BaseAddress!));
    }

    [Fact(DisplayName = "USER-04: Запрос профиля без access-токена отклоняется")]
    public async Task ProfileRequiresAccessToken()
    {
        using var client = environment.CreateClient(out _);
        var id = await RegisterAsync(client, NewRegistration());
        using var response = await client.GetAsync($"{User}/{id}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact(DisplayName = "USER-05: Некорректный телефон отклоняется и профиль сохраняется")]
    public async Task InvalidUpdateKeepsProfileUnchanged()
    {
        using var client = environment.CreateClient(out _);
        var registration = NewRegistration();
        var id = await RegisterAsync(client, registration);
        await LoginAsync(client, registration, id);

        using var update = await client.PutAsJsonAsync(User, new PutUserInfo
        {
            Id = id,
            Name = "Пётр",
            PhoneNumber = "123"
        });
        await AssertErrorAsync(update, HttpStatusCode.UnprocessableEntity, ErrorCode.PhoneNumberError);

        using var response = await client.GetAsync($"{User}/{id}");
        var profile = await ReadSuccessAsync<GetUser>(response);
        Assert.Equal(registration.Name, profile.Name);
        Assert.Equal(registration.PhoneNumber, profile.PhoneNumber);
    }

    private RegistrDTO NewRegistration() => NewRegistration(environment.RoleId);

    internal static RegistrDTO NewRegistration(Guid roleId)
    {
        var login = $"test{Guid.NewGuid():N}"[..16];
        const string password = "CourseTest9!";
        return new RegistrDTO
        {
            RoleId = roleId,
            Login = login,
            Email = $"{login}@example.test",
            Password = password,
            RepeatPassword = password,
            Name = "Иван",
            Surname = "Иванов",
            Patronymic = "Иванович",
            PhoneNumber = "+79990000001",
            CardNumber = "1111111111111111"
        };
    }

    internal static async Task<Guid> RegisterAsync(HttpClient client, RegistrDTO registration)
    {
        using var response = await client.PostAsJsonAsync($"{Auth}/registr", registration);
        var id = await ReadSuccessAsync<Guid>(response);
        Assert.NotEqual(Guid.Empty, id);
        return id;
    }

    internal static async Task<AnswerLoginDTO> LoginAsync(HttpClient client, RegistrDTO registration, Guid id)
    {
        using var response = await client.PostAsJsonAsync($"{Auth}/login", new LoginDTO
        {
            Login = registration.Login,
            Password = registration.Password
        });
        var session = await ReadSuccessAsync<AnswerLoginDTO>(response);
        Assert.Equal(id, session.UserId);
        Assert.False(string.IsNullOrWhiteSpace(session.Token));
        Assert.True(session.ExpireMinutes > 0);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return session;
    }

    internal static async Task<T> ReadSuccessAsync<T>(HttpResponseMessage response)
    {
        var result = await ReadResultAsync<T>(response, HttpStatusCode.OK);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Null(result.Code);
        Assert.NotNull(result.Value);
        return result.Value;
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, ErrorCode code)
    {
        var result = await ReadResultAsync<object>(response, status);
        Assert.False(result.IsSuccess);
        Assert.Equal(code, result.Code);
    }

    private static async Task<ApiResult<T>> ReadResultAsync<T>(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.True(response.StatusCode == status,
            $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.AbsolutePath}: " +
            $"ожидался HTTP {(int)status}, получен HTTP {(int)response.StatusCode}.");
        return Assert.IsType<ApiResult<T>>(await response.Content.ReadFromJsonAsync<ApiResult<T>>());
    }

    private sealed record ApiResult<T>(bool IsSuccess, T? Value, ErrorCode? Code, string? ErrorMessage);
}

public sealed class UserOwnershipTests(FacilityTestEnvironment environment) : IClassFixture<FacilityTestEnvironment>
{
    [Fact(DisplayName = "USER-07: UserService проверяет владельца объекта через gRPC")]
    public async Task OwnershipReflectsFacilityOwner()
    {
        using var owner = environment.CreateClient(out _);
        using var otherUser = environment.CreateClient(out _);
        using var anonymous = environment.CreateClient(out _);
        await RegisterAndLoginAsync(owner);
        await RegisterAndLoginAsync(otherUser);
        var (facilityId, _, _) = await FacilityTests.CreateFacilityAsync(owner, "Объект для проверки gRPC");
        var path = $"users/user/facilities/{facilityId}/ownership";

        using var owned = await owner.GetAsync(path);
        Assert.True(await UserTests.ReadSuccessAsync<bool>(owned));

        using var notOwned = await otherUser.GetAsync(path);
        Assert.False(await UserTests.ReadSuccessAsync<bool>(notOwned));

        using var missing = await owner.GetAsync($"users/user/facilities/{Guid.NewGuid()}/ownership");
        Assert.False(await UserTests.ReadSuccessAsync<bool>(missing));

        using var unauthorized = await anonymous.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    private async Task RegisterAndLoginAsync(HttpClient client)
    {
        var registration = UserTests.NewRegistration(environment.RoleId);
        var id = await UserTests.RegisterAsync(client, registration);
        await UserTests.LoginAsync(client, registration, id);
    }
}
