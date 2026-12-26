using System.Net;
using DataAccess.Cloudflare_Ai_Api;
using DataAccess.Gemini_Ai_Api;
using DataAccess.Groq_Ai_Api;
using DataAccess.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

static SocketsHttpHandler CreateOptimizedHandler() => new()
{
    AutomaticDecompression = DecompressionMethods.All,
    PooledConnectionLifetime = TimeSpan.FromMinutes(10),
    EnableMultipleHttp2Connections = true
};

builder.Services.Configure<GeminiOptions>(
    builder.Configuration.GetSection("Gemini"));
builder.Services.AddHttpClient<GeminiService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(60);
    })
    .ConfigurePrimaryHttpMessageHandler(CreateOptimizedHandler);

builder.Services.Configure<GroqOptions>(
    builder.Configuration.GetSection("Groq"));
builder.Services.AddHttpClient<GroqService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(60);
    })
    .ConfigurePrimaryHttpMessageHandler(CreateOptimizedHandler);

builder.Services.Configure<cloudflareOptions>(
    builder.Configuration.GetSection("Cloudflare"));
builder.Services.AddHttpClient<CloudflareService>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(60);
    })
    .ConfigurePrimaryHttpMessageHandler(CreateOptimizedHandler);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader());
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthorization();

app.MapControllers();

app.Run();
