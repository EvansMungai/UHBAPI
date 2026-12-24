using System.Reflection;

namespace UHB.Extensions;

public static class HostApplicationBuilderExtensions
{
    public static IHost BuildApp(this IHostApplicationBuilder builder, bool useStreamableHttp)
    {
        Assembly? entryAssembly = Assembly.GetEntryAssembly();

        if (useStreamableHttp)
        {
            builder.Services
                .AddMcpServer()
                .WithHttpTransport(o => o.Stateless = true)
                .AddAuthorizationFilters()
                .WithPromptsFromAssembly(entryAssembly)
                .WithResourcesFromAssembly(entryAssembly)
                .WithToolsFromAssembly(entryAssembly);

            WebApplication webApp = (builder as WebApplicationBuilder)!.Build();

            // Middleware (exception handling, CORS, auth, Swagger, Minimal API routes)
            // must be configured before /mcp is mapped so it wraps the MCP endpoint.
            webApp.ConfigureMiddleware();

            if (!webApp.Environment.IsDevelopment())
            {
                webApp.UseHttpsRedirection();
            }

            // Same default JWT scheme and policies as the API; anonymous callers get 401.
            webApp.MapMcp("/mcp").RequireAuthorization();

            return webApp;
        }

        builder.Services
            .AddMcpServer()
            .WithStdioServerTransport()
            .WithPromptsFromAssembly(entryAssembly)
            .WithResourcesFromAssembly(entryAssembly)
            .WithToolsFromAssembly(entryAssembly);

        IHost? consoleApp = (builder as HostApplicationBuilder)!.Build();

        return consoleApp;
    }
}
