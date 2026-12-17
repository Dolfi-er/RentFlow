using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FacilityService.DTOs.AddressDTOs;
using FacilityService.DTOs.ApplicationDTOs;
using FacilityService.DTOs.CategoryDTOs;
using FacilityService.DTOs.FacilityDTOs;
using FacilityService.DTOs.StatusDTOs;
using FacilityService.DTOs.TypeDTOs;
using MongoDB.Bson;

namespace Backend.Tests;

public sealed class FacilityTestEnvironment : UserTestEnvironment
{
    protected override bool StartFacilities => true;
}

public sealed class FacilityTests(FacilityTestEnvironment environment) : IClassFixture<FacilityTestEnvironment>
{
    private const string Facilities = "facilities/facility";
    private const string Addresses = "facilities/addresses";
    private const string Types = "facilities/types";
    private const string Files = "facilities/file";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new ObjectIdConverter() }
    };

    [Fact(DisplayName = "FAC-01: Создание, чтение, обновление и удаление адреса")]
    public async Task AddressLifecycle()
    {
        using var client = environment.CreateClient(out _);
        var request = new PostAddressDTO
        {
            Town = "Москва", Street = "Тестовая", HouseNumber = 7, Floor = 3, Apartment = 18, Entrance = 2
        };
        var id = await PostAsync(client, Addresses, request);
        var path = $"{Addresses}/{id}";
        var original = await GetAsync<GetAddressDTO>(client, path);
        Assert.Equal((id, "Москва", "Тестовая", 7, 3, 18, 2), AddressFields(original));
        Assert.Contains(await GetAsync<GetAddressDTO[]>(client, Addresses), address => address.Id == id);

        using var update = await client.PutAsJsonAsync(path, new PutAddressDTO
        {
            Town = "Тверь", Street = "Новая", HouseNumber = 9, Floor = 4, Apartment = 25, Entrance = 3
        });
        AssertStatus(HttpStatusCode.NoContent, update);
        Assert.Equal((id, "Тверь", "Новая", 9, 4, 25, 3), AddressFields(await GetAsync<GetAddressDTO>(client, path)));

        using var delete = await client.DeleteAsync(path);
        AssertStatus(HttpStatusCode.NoContent, delete);
        await AssertMissingAsync(client, path);
    }

    [Fact(DisplayName = "FAC-02: Создание, чтение и удаление статуса")]
    public Task StatusLifecycle() => CheckLookupAsync<GetStatusDTO>("facilities/statuses",
        name => new PostStatusDTO { Name = name }, status => (status.Id, status.Name));

    [Fact(DisplayName = "FAC-03: Создание, чтение и удаление категории")]
    public Task CategoryLifecycle() => CheckLookupAsync<GetCategoryDTO>("facilities/categories",
        name => new PostCategoryDTO { Name = name }, category => (category.Id, category.Name));

    [Fact(DisplayName = "FAC-04: Создание, чтение и удаление типа")]
    public Task TypeLifecycle() => CheckLookupAsync<GetTypeDTO>(Types,
        name => new PostTypeDTO { Name = name }, type => (type.Id, type.Name));

    [Fact(DisplayName = "FAC-05: Загрузка, скачивание и удаление файла")]
    public async Task FileLifecycle()
    {
        using var client = environment.CreateClient(out _);
        using var outsider = environment.CreateClient(out _);
        await AuthorizeAsync(client);
        await AuthorizeAsync(outsider);
        var bytes = "Facility test file"u8.ToArray();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", "test.txt");
        using var upload = await client.PostAsync($"{Files}/upload", form);
        AssertStatus(HttpStatusCode.OK, upload);
        var id = await upload.Content.ReadAsStringAsync();
        Assert.True(ObjectId.TryParse(id, out _), $"Expected a GridFS ObjectId, received {id}");

        await AssertMissingAsync(outsider, $"{Files}/download/{id}");
        using var outsiderDelete = await outsider.DeleteAsync($"{Files}/remove/{id}");
        AssertStatus(HttpStatusCode.NotFound, outsiderDelete);

        using var download = await client.GetAsync($"{Files}/download/{id}");
        AssertStatus(HttpStatusCode.OK, download);
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal("application/octet-stream", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("test.txt", download.Content.Headers.ContentDisposition?.FileNameStar);

        using var delete = await client.DeleteAsync($"{Files}/remove/{id}");
        AssertStatus(HttpStatusCode.OK, delete);
        await AssertMissingAsync(client, $"{Files}/download/{id}");
    }

    [Fact(DisplayName = "FAC-06: Создание объекта, чтение по ID и общий список")]
    public async Task CreateAndReadFacility()
    {
        using var client = environment.CreateClient(out _);
        var owner = await AuthorizeAsync(client);
        var (id, _, typeName) = await CreateFacilityAsync(client, "Мастерская");
        var facility = await GetAsync<GetFacilityDTO>(client, $"{Facilities}/{id}");

        Assert.Equal((id, owner, typeName, "Мастерская", "Описание объекта", 12000),
            (facility.Id, facility.OwnerId, facility.TypeName, facility.Name, facility.Description, facility.RentPrice));
        Assert.Equal(("Москва", "Тестовая", 7, 3, 18, 2),
            (facility.Town, facility.Street, facility.HouseNumber, facility.Floor, facility.Apartment, facility.Entrance));
        Assert.Equal("Не сдаётся", facility.RentStatus);
        Assert.Contains(await GetAsync<GetFacilityDTO[]>(client, Facilities), item => item.Id == id);
    }

    [Fact(DisplayName = "FAC-07: Список объектов владельца определяется по JWT")]
    public async Task GetFacilitiesByOwner()
    {
        using var owner = environment.CreateClient(out _);
        using var other = environment.CreateClient(out _);
        var ownerId = await AuthorizeAsync(owner);
        await AuthorizeAsync(other);
        var (id, _, _) = await CreateFacilityAsync(owner, "Объект владельца");
        await CreateFacilityAsync(other, "Другой объект");

        var facility = Assert.Single(await GetAsync<GetFacilityDTO[]>(owner, $"{Facilities}/owner"));
        Assert.Equal((id, ownerId), (facility.Id, facility.OwnerId));
    }

    [Fact(DisplayName = "FAC-08: Обновление объекта и замена вложения")]
    public async Task UpdateFacilityAndReplaceAttachment()
    {
        using var client = environment.CreateClient(out _);
        var owner = await AuthorizeAsync(client);
        var (id, typeId, _) = await CreateFacilityAsync(client, "До обновления", "original");
        var path = $"{Facilities}/{id}";
        var before = await GetAsync<GetFacilityDTO>(client, path);
        var original = Assert.Single(before.Applications);
        Assert.Equal("original", await GetFileAsync(client, original.DocumentId));

        using var form = FacilityForm(typeId, "После обновления", "Новое описание", 15000, "replacement");
        using var update = await client.PutAsync(path, form);
        AssertStatus(HttpStatusCode.NoContent, update);

        var after = await GetAsync<GetFacilityDTO>(client, path);
        Assert.Equal((id, owner, "После обновления", "Новое описание", 15000),
            (after.Id, after.OwnerId, after.Name, after.Description, after.RentPrice));
        Assert.Equal((before.Town, before.Street, before.Apartment), (after.Town, after.Street, after.Apartment));
        var replacement = Assert.Single(after.Applications);
        Assert.Equal(id, replacement.FacilityId);
        Assert.NotEqual(original.DocumentId, replacement.DocumentId);
        Assert.Equal("replacement", await GetFileAsync(client, replacement.DocumentId));
        await AssertMissingAsync(client, $"{Files}/download/{original.DocumentId}");
    }

    [Fact(DisplayName = "FAC-09: Удаление объекта и его вложения")]
    public async Task DeleteFacilityAndAttachment()
    {
        using var client = environment.CreateClient(out _);
        await AuthorizeAsync(client);
        var (id, _, _) = await CreateFacilityAsync(client, "Под удаление", "attachment");
        var path = $"{Facilities}/{id}";
        var attachment = Assert.Single((await GetAsync<GetFacilityDTO>(client, path)).Applications);
        Assert.Equal("attachment", await GetFileAsync(client, attachment.DocumentId));

        using var delete = await client.DeleteAsync(path);
        AssertStatus(HttpStatusCode.NoContent, delete);
        await AssertMissingAsync(client, path);
        await AssertMissingAsync(client, $"{Files}/download/{attachment.DocumentId}");
    }

    [Fact(DisplayName = "FAC-10: Назначение и снятие арендатора")]
    public async Task AppointAndRemoveRenter()
    {
        using var client = environment.CreateClient(out _);
        using var renter = environment.CreateClient(out _);
        await AuthorizeAsync(client);
        var renterId = await AuthorizeAsync(renter);
        var (id, _, _) = await CreateFacilityAsync(client, "Под аренду");
        var path = $"{Facilities}/{id}";

        using var appoint = await client.PostAsync($"{path}/appoint-renter/{renterId}", null);
        AssertStatus(HttpStatusCode.NoContent, appoint);
        Assert.Equal("Сдаётся", (await GetAsync<GetFacilityDTO>(client, path)).RentStatus);
        using var remove = await client.PostAsync($"{path}/remove-renter", null);
        AssertStatus(HttpStatusCode.NoContent, remove);
        Assert.Equal("Не сдаётся", (await GetAsync<GetFacilityDTO>(client, path)).RentStatus);
    }

    [Fact(DisplayName = "FAC-11: Создание объекта без JWT отклоняется")]
    public async Task CreateRequiresJwt()
    {
        using var client = environment.CreateClient(out _);
        var typeId = await PostAsync(client, Types, new PostTypeDTO { Name = $"Тип {Guid.NewGuid():N}" });
        using var form = FacilityForm(typeId, "Без JWT", "Описание", 12000, null, includeAddress: true);
        using var response = await client.PostAsync(Facilities, form);
        AssertStatus(HttpStatusCode.Unauthorized, response);
    }

    [Fact(DisplayName = "FAC-12: Посторонний пользователь не может изменить карточку объекта")]
    public async Task OutsiderCannotUpdateFacility()
    {
        using var owner = environment.CreateClient(out _);
        using var outsider = environment.CreateClient(out _);
        await AuthorizeAsync(owner);
        await AuthorizeAsync(outsider);
        var (id, typeId, _) = await CreateFacilityAsync(owner, "Объект владельца", "owner attachment");
        var path = $"{Facilities}/{id}";

        using var form = FacilityForm(typeId, "Чужая правка", "Описание", 15000, null);
        using var response = await outsider.PutAsync(path, form);
        AssertStatus(HttpStatusCode.NotFound, response);
        var facility = await GetAsync<GetFacilityDTO>(owner, path);
        Assert.Equal("Объект владельца", facility.Name);
        var attachment = Assert.Single(facility.Applications);
        Assert.Equal("owner attachment", await GetFileAsync(owner, attachment.DocumentId));
    }

    [Fact(DisplayName = "FAC-13: Чтение и удаление чужого объекта отклоняются")]
    public async Task OutsiderCannotReadOrDeleteFacility()
    {
        using var owner = environment.CreateClient(out _);
        using var outsider = environment.CreateClient(out _);
        await AuthorizeAsync(owner);
        await AuthorizeAsync(outsider);
        var (id, _, _) = await CreateFacilityAsync(owner, "Закрытая карточка", "document");
        var path = $"{Facilities}/{id}";

        await AssertMissingAsync(outsider, path);
        Assert.DoesNotContain(await GetAsync<GetFacilityDTO[]>(outsider, Facilities), item => item.Id == id);
        using var delete = await outsider.DeleteAsync(path);
        AssertStatus(HttpStatusCode.NotFound, delete);

        await AssertMissingAsync(outsider, $"{Addresses}/{id}");
        Assert.DoesNotContain(await GetAsync<GetAddressDTO[]>(outsider, Addresses), item => item.Id == id);
        using var deleteAddress = await outsider.DeleteAsync($"{Addresses}/{id}");
        AssertStatus(HttpStatusCode.NotFound, deleteAddress);

        var saved = await GetAsync<GetFacilityDTO>(owner, path);
        Assert.Equal("Закрытая карточка", saved.Name);
        Assert.Equal("document", await GetFileAsync(owner, Assert.Single(saved.Applications).DocumentId));
    }

    [Fact(DisplayName = "FAC-14: Скачивание и удаление чужого документа отклоняются")]
    public async Task OutsiderCannotReadOrDeleteFacilityDocument()
    {
        using var owner = environment.CreateClient(out _);
        using var outsider = environment.CreateClient(out _);
        await AuthorizeAsync(owner);
        await AuthorizeAsync(outsider);
        var (id, _, _) = await CreateFacilityAsync(owner, "Документы владельца", "private document");
        var (otherId, _, _) = await CreateFacilityAsync(outsider, "Объект второго пользователя");
        var path = $"{Facilities}/{id}";
        var document = Assert.Single((await GetAsync<GetFacilityDTO>(owner, path)).Applications);

        await AssertMissingAsync(outsider, $"{Files}/download/{document.DocumentId}");
        using var delete = await outsider.DeleteAsync($"{Files}/remove/{document.DocumentId}");
        AssertStatus(HttpStatusCode.NotFound, delete);
        using var unlink = await outsider.DeleteAsync($"facilities/applications/{document.Id}");
        AssertStatus(HttpStatusCode.NotFound, unlink);
        Assert.DoesNotContain(await GetAsync<GetApplicationDTO[]>(outsider, "facilities/applications"),
            item => item.DocumentId == document.DocumentId);
        using var attach = await outsider.PostAsJsonAsync("facilities/applications", new PostApplicationDTO
        {
            DocumentId = document.DocumentId, FacilityId = otherId, ContentType = "text/plain"
        }, JsonOptions);
        AssertStatus(HttpStatusCode.NotFound, attach);
        Assert.Equal("private document", await GetFileAsync(owner, document.DocumentId));

        using var ownerDelete = await owner.DeleteAsync($"{Files}/remove/{document.DocumentId}");
        AssertStatus(HttpStatusCode.OK, ownerDelete);
        Assert.Empty((await GetAsync<GetFacilityDTO>(owner, path)).Applications);
        await AssertMissingAsync(owner, $"{Files}/download/{document.DocumentId}");
    }

    [Fact(DisplayName = "FAC-15: Назначать и снимать арендатора может только владелец")]
    public async Task OutsiderCannotManageRenter()
    {
        using var owner = environment.CreateClient(out _);
        using var renter = environment.CreateClient(out _);
        using var outsider = environment.CreateClient(out _);
        await AuthorizeAsync(owner);
        var renterId = await AuthorizeAsync(renter);
        var outsiderId = await AuthorizeAsync(outsider);
        var (id, _, _) = await CreateFacilityAsync(owner, "Аренда", "renter document");
        var path = $"{Facilities}/{id}";
        await AssertMissingAsync(renter, path);

        using var unauthorizedAppoint = await outsider.PostAsync($"{path}/appoint-renter/{outsiderId}", null);
        AssertStatus(HttpStatusCode.NotFound, unauthorizedAppoint);
        Assert.Equal("Не сдаётся", (await GetAsync<GetFacilityDTO>(owner, path)).RentStatus);
        using var appoint = await owner.PostAsync($"{path}/appoint-renter/{renterId}", null);
        AssertStatus(HttpStatusCode.NoContent, appoint);

        var rented = await GetAsync<GetFacilityDTO>(renter, path);
        var document = Assert.Single(rented.Applications);
        Assert.Equal("renter document", await GetFileAsync(renter, document.DocumentId));
        using var renterDelete = await renter.DeleteAsync($"{Files}/remove/{document.DocumentId}");
        AssertStatus(HttpStatusCode.NotFound, renterDelete);
        using var unauthorizedRemove = await outsider.PostAsync($"{path}/remove-renter", null);
        AssertStatus(HttpStatusCode.NotFound, unauthorizedRemove);
        Assert.Equal("Сдаётся", (await GetAsync<GetFacilityDTO>(renter, path)).RentStatus);

        using var remove = await owner.PostAsync($"{path}/remove-renter", null);
        AssertStatus(HttpStatusCode.NoContent, remove);
        await AssertMissingAsync(renter, path);
        await AssertMissingAsync(renter, $"{Files}/download/{document.DocumentId}");
    }

    private async Task CheckLookupAsync<T>(string path, Func<string, object> request,
        Func<T, (Guid Id, string Name)> fields)
    {
        using var client = environment.CreateClient(out _);
        var name = $"Тест {Guid.NewGuid():N}";
        var id = await PostAsync(client, path, request(name));
        Assert.Contains((await GetAsync<T[]>(client, path)).Select(fields), item => item == (id, name));
        using var delete = await client.DeleteAsync($"{path}/{id}");
        AssertStatus(HttpStatusCode.NoContent, delete);
        Assert.DoesNotContain((await GetAsync<T[]>(client, path)).Select(fields), item => item.Id == id);
    }

    private async Task<Guid> AuthorizeAsync(HttpClient client)
    {
        var registration = UserTests.NewRegistration(environment.RoleId);
        var id = await UserTests.RegisterAsync(client, registration);
        await UserTests.LoginAsync(client, registration, id);
        return id;
    }

    internal static async Task<(Guid Id, Guid TypeId, string TypeName)> CreateFacilityAsync(
        HttpClient client, string name, string? attachment = null)
    {
        var typeName = $"Тип {Guid.NewGuid():N}";
        var typeId = await PostAsync(client, Types, new PostTypeDTO { Name = typeName });
        using var form = FacilityForm(typeId, name, "Описание объекта", 12000, attachment, includeAddress: true);
        using var response = await client.PostAsync(Facilities, form);
        return (await ReadIdAsync(response), typeId, typeName);
    }

    private static MultipartFormDataContent FacilityForm(Guid typeId, string name, string description,
        int price, string? attachment, bool includeAddress = false)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(typeId.ToString()), "TypeId");
        form.Add(new StringContent(name), "Name");
        form.Add(new StringContent(description), "Description");
        form.Add(new StringContent(price.ToString()), "RentPrice");
        if (includeAddress)
        {
            form.Add(new StringContent("Москва"), "Town");
            form.Add(new StringContent("Тестовая"), "Street");
            form.Add(new StringContent("7"), "HouseNumber");
            form.Add(new StringContent("3"), "Floor");
            form.Add(new StringContent("18"), "Apartment");
            form.Add(new StringContent("2"), "Entrance");
        }
        if (attachment is not null)
            form.Add(new StringContent(attachment), "Files", "attachment.txt");
        return form;
    }

    private static (Guid, string, string, int, int, int, int) AddressFields(GetAddressDTO address) =>
        (address.Id, address.Town, address.Street, address.HouseNumber, address.Floor, address.Apartment, address.Entrance);

    private static async Task<Guid> PostAsync(HttpClient client, string path, object request)
    {
        using var response = await client.PostAsJsonAsync(path, request);
        return await ReadIdAsync(response);
    }

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response)
    {
        AssertStatus(HttpStatusCode.OK, response);
        var id = await response.Content.ReadFromJsonAsync<Guid>();
        Assert.NotEqual(Guid.Empty, id);
        return id;
    }

    private static async Task<T> GetAsync<T>(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        AssertStatus(HttpStatusCode.OK, response);
        return Assert.IsType<T>(await response.Content.ReadFromJsonAsync<T>(JsonOptions));
    }

    private static async Task<string> GetFileAsync(HttpClient client, ObjectId id)
    {
        using var response = await client.GetAsync($"{Files}/download/{id}");
        AssertStatus(HttpStatusCode.OK, response);
        return await response.Content.ReadAsStringAsync();
    }

    private static async Task AssertMissingAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        AssertStatus(HttpStatusCode.NotFound, response);
    }

    private static void AssertStatus(HttpStatusCode expected, HttpResponseMessage response) =>
        Assert.True(response.StatusCode == expected,
            $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.AbsolutePath}: " +
            $"expected HTTP {(int)expected}, received HTTP {(int)response.StatusCode}.");
}
