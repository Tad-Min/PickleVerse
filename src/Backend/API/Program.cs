using API.Configuration;
using System.Text;
using Entities.Configuration;
using StackExchange.Redis;
using Services;
using Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
// Media playback URLs contain a short-lived grant in the query string.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Configure Jwt:Key with at least 32 bytes.");

// The API composition root owns configuration binding and Redis connection setup.
var redisSettings = builder.Configuration.GetSection("Redis").Get<RedisSettings>()
    ?? throw new InvalidOperationException("Redis configuration is required.");
redisSettings.Validate();
builder.Services.AddSingleton(redisSettings);
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisSettings.ConnectionString));

builder.Services.AddPickleVerseServices(builder.Configuration);
builder.Services.AddSingleton<ISocialEvents, API.Hubs.SocialEvents>();
builder.Services.AddSignalR(options => options.MaximumReceiveMessageSize = 8 * 1024)
    .AddStackExchangeRedis(redisSettings.ConnectionString, options =>
        options.Configuration.ChannelPrefix = RedisChannel.Literal(redisSettings.KeyPrefix + "social-hub"));

ApiHosting.RegisterHttpServices(builder.Services);
ApiHosting.RegisterSecurity(builder.Services, builder.Configuration, jwtKey);
ApiHosting.RegisterApiResponses(builder.Services);

var app = builder.Build();
await ApiHosting.InitializeStorage(app);
ApiHosting.ConfigureRequestPipeline(app);

app.MapControllers();
app.MapHub<API.Hubs.SocialHub>("/api/Game/social/hub", options => options.CloseOnAuthenticationExpiration = true);
app.MapGet("/health/ready", ApiHosting.Readiness);

app.Run();
