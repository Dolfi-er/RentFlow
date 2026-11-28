using DotNetEnv;
using FacilityService.Extensions;
using Microsoft.AspNetCore.Server.Kestrel.Core;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

if (!builder.Configuration.GetSection("Kestrel:Endpoints").Exists())
{
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.ListenAnyIP(5252, o => o.Protocols = HttpProtocols.Http1);
        options.ListenAnyIP(5103, o =>
        {
            o.UseHttps();
            o.Protocols = HttpProtocols.Http2;
        });
    });
}
builder.Services.AddServices(builder.Configuration);

var app = builder.Build();

app.ConfigureApp();

app.Run();
