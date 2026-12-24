using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using System.Text.Json;
using UHB.Extensions.RouteHandlers;

namespace UHB.Endpoints;

public class ChatEndpoints : IRouteRegistrar
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/chat", async (ChatRequest request, IChatClient chat, IConfiguration configuration, ILoggerFactory loggerFactory, HttpContext ctx, CancellationToken ct) =>
        {
            ILogger logger = loggerFactory.CreateLogger("ChatEndpoint");

            if (request.Messages is null || request.Messages.Count == 0)
                return Results.BadRequest("At least one message is required.");

            List<ChatMessage> history = request.Messages
                .Select(m => new ChatMessage(
                    m.Role == "user" ? ChatRole.User : ChatRole.Assistant,
                    m.Content))
                .ToList();

            // Connect to MCP before streaming starts, so failures return a normal error.
            McpClient mcp;
            IList<McpClientTool> tools;
            try
            {
                mcp = await McpClient.CreateAsync(
                    new HttpClientTransport(new HttpClientTransportOptions
                    {
                        Endpoint = new Uri(configuration["Mcp:Url"]!),
                        AdditionalHeaders = new Dictionary<string, string>
                        {
                            // Forward the user's token so the MCP server applies their permissions.
                            ["Authorization"] = ctx.Request.Headers.Authorization.ToString()
                        }
                    }),
                    cancellationToken: ct);

                tools = await mcp.ListToolsAsync(cancellationToken: ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Could not connect to the MCP server");
                return Results.Problem("The assistant's tools are unavailable right now.", statusCode: 503);
            }

            await using (mcp)
            {
                ChatOptions options = new ChatOptions { Tools = [.. tools] };

                ctx.Response.ContentType = "text/event-stream";

                try
                {
                    await foreach (var update in chat.GetStreamingResponseAsync(history, options, ct))
                    {
                        if (string.IsNullOrEmpty(update.Text)) continue;

                        // JSON-encode each chunk so newlines don't break SSE framing.
                        await ctx.Response.WriteAsync($"data: {JsonSerializer.Serialize(update.Text)}\n\n", ct);
                        await ctx.Response.Body.FlushAsync(ct);
                    }
                }
                catch (OperationCanceledException)
                {
                    // The user closed the page; nothing to do.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Chat request failed");
                    await ctx.Response.WriteAsync("event: error\ndata: \"The assistant is unavailable right now.\"\n\n", ct);
                }
            }

            return Results.Empty;
        })
        .RequireAuthorization();
    }
}

public sealed record ChatRequest(List<ChatTurn> Messages);
public sealed record ChatTurn(string Role, string Content);