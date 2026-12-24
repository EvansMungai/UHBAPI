using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;

namespace UHB.McpTools;

internal static class McpAuthorization
{
    /// <summary>
    /// Checks a policy that depends on a tool's arguments. A null user means the stdio
    /// transport, a local process with no HTTP identity.
    /// </summary>
    public static async Task RequirePolicyAsync(this IAuthorizationService authorization, ClaimsPrincipal? user, string policy)
    {
        if (user is null)
            return;

        if (!(await authorization.AuthorizeAsync(user, policy)).Succeeded)
            throw new McpException("Access denied: your role does not permit this request.");
    }
}
