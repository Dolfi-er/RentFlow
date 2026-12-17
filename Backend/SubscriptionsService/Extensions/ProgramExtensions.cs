using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using SubscriptionsService.Models;
using SubscriptionsService.Repositories;
using SubscriptionsService.Services;

namespace SubscriptionsService.Extensions;

public static class ProgrammExtensions
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllersWithViews()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
                options.JsonSerializerOptions.WriteIndented = false;
            });

        string dbHost = configuration["DB_HOST"]!;
        string dbPort = configuration["DB_PORT"]!;
        string dbName = configuration["DB_NAME"]!;
        string dbUser = configuration["DB_USER"]!;
        string dbPassword = configuration["DB_PASSWORD"]!;
        string connectionString = $"Host={dbHost};Port={dbPort};Database={dbName};Username={dbUser};Password={dbPassword}";

        services.AddDbContext<Context>(options => options.UseNpgsql(connectionString));

        services.AddHttpContextAccessor();
        services.AddScoped<ITokenAccessor, TokenAccessor>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<IMySubscriptionService, MySubscriptionService>();
        services.AddHttpClient<YooKassaDemoClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.yookassa.ru/v3/");
            if (configuration["DOTNET_ENVIRONMENT"] == "Testing")
            {
                if (!Uri.TryCreate(configuration["YooKassa:TestBaseUrl"], UriKind.Absolute, out var testUrl) ||
                    testUrl.Scheme != Uri.UriSchemeHttp || !testUrl.IsLoopback)
                    throw new InvalidOperationException("YooKassa:TestBaseUrl must be a loopback HTTP URL.");

                client.BaseAddress = testUrl;
            }
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "UserService",
                Version = "v1"
            });
        });
        return services;
    }

    public static WebApplication ConfigureApp(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", " v1");
            c.RoutePrefix = string.Empty; 
        });

        app.ApplyMigrations();

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        return app;
    }
}
