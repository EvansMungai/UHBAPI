using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using UHB.Features.AuthenticationManagement.Services.Authentication.Token;

namespace UHB.McpTools;

internal static class McpAuthorization
{
    /// <summary>
    /// Returns the registration number a Student caller is restricted to, or null for callers
    /// without that restriction (staff, and the stdio transport). A Student token without a
    /// registration number is refused.
    /// </summary>
    public static string? GetStudentScope(this ClaimsPrincipal? user)
    {
        if (user is null || !user.IsInRole("Student"))
            return null;

        var regNo = user.FindFirst(TokenService.RegNoClaimType)?.Value;
        if (string.IsNullOrWhiteSpace(regNo))
            throw new UnauthorizedAccessException("Access denied: your token has no registration number. Log in again.");

        return regNo;
    }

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
