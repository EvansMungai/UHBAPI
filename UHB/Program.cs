using UHB.Extensions;
using UHB.Extensions.ServiceHandlers;

// Load .env before building so its values flow into configuration.
DotNetEnv.Env.Load();

bool useStreamableHttp = !IsStdioMode(args);

IHostApplicationBuilder builder = useStreamableHttp
    ? WebApplication.CreateBuilder(args)
    : Host.CreateApplicationBuilder(args);

builder.Configuration.AddEnvironmentVariables();

if (!useStreamableHttp)
{
    // stdout is reserved for MCP JSON-RPC messages; route all logs to stderr.
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole(options =>
    {
        options.LogToStandardErrorThreshold = LogLevel.Trace;
    });
}

builder.Services.RegisterServices(builder.Configuration);
if (useStreamableHttp)
{
    builder.Services.ConfigureChatClient(builder.Configuration);
}

var app = builder.BuildApp(useStreamableHttp);

await app.RunAsync();

static bool IsStdioMode(string[] args) =>
    args.Contains("--stdio", StringComparer.OrdinalIgnoreCase) ||
    string.Equals(Environment.GetEnvironmentVariable("UseStdio"), "true", StringComparison.OrdinalIgnoreCase);
