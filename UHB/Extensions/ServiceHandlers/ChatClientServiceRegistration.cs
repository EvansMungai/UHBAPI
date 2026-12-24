using Google.GenAI;
using Microsoft.Extensions.AI;

namespace UHB.Extensions.ServiceHandlers;

public static class ChatClientServiceRegistration
{
    public static void ConfigureChatClient(this IServiceCollection services, IConfiguration configuration)
    {
        string model = GetRequiredValue(configuration, "Gemini:Model");

        // The MCP client is created per request; only verify here that its URL is configured.
        GetRequiredValue(configuration, "Mcp:Url");

        // The Google.GenAI client reads the API key from the GOOGLE_API_KEY environment variable.
        services.AddSingleton<IChatClient>(_ => new Client()
            .AsIChatClient(model)
            .AsBuilder()
            .UseFunctionInvocation()
            .Build());
    }

    private static string GetRequiredValue(IConfiguration configuration, string key)
    {
        string? value = configuration[key];

        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Missing required configuration value '{key}'.");

        return value;
    }
}
