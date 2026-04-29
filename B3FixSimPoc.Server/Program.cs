using B3FixSimPoc.Server.Fix;
using B3FixSimPoc.Server.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();
builder.Services.AddSingleton<FixSessionRegistry>();
builder.Services.AddSingleton<B3FixApplication>();
builder.Services.AddHostedService<FixEngineHostedService>();

var app = builder.Build();

app.MapGrpcService<OrderSimulatorGrpcService>();
app.MapGet("/", () => "B3 FIX gRPC simulator is running.");

app.Run();
