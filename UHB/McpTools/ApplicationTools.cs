using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Security.Claims;
using UHB.Application.Dtos.Application;
using UHB.Application.Usecases.Applications;
using UHB.Features.StudentManagement;

namespace UHB.McpTools;

[McpServerToolType]
public static class ApplicationTools
{
    [Authorize(Policy = "CanAccessEverything")]
    [McpServerTool, Description(
        "Gets the hostel applications the caller is allowed to see; use it to list or to count them. " +
        "Students see only their own applications, matrons only accepted or assigned ones. " +
        "With no arguments, the result is every application visible to the caller, so for 'how many' " +
        "count the returned items. All arguments are optional and combine: each one narrows the result.")]
    public static async Task<List<ApplicationDto>> GetApplications(IApplicationService service, StudentAccess access, RequestContext<CallToolRequestParams> context,
        [Description("Optional application number. Omit unless asking about one specific application.")] int? id = null,
        [Description("Optional student registration number, including forward slashes, e.g. 'SCT211-0001/2023'. Pass it as-is; do not URL-encode it. Omit for the caller's own or all applications.")] string? regNo = null,
        [Description("Optional filter: 'accepted', 'rejected' or 'assigned' (a room has been assigned). Any other value or omitted applies no filter.")] string? filter = null)
    {
        // The stdio transport has no HTTP caller to identify, so it gets no application data.
        if (context.User?.Identity?.IsAuthenticated != true)
            throw new McpException("Access denied: applications are only available to a signed-in caller over HTTP.");

        return await GetVisibleApplicationsAsync(service, access, context.User, id, regNo, filter);
    }

    [Authorize(Policy = "CanAccessStudentDetails")]
    [McpServerTool, Description("Creates a new hostel application and returns the created application.")]
    public static async Task<ApplicationDto> CreateApplication(IApplicationService service, StudentAccess access, RequestContext<CallToolRequestParams> context,
        [Description("The application details to create.")] ApplicationCreateDto application)
    {
        await access.ScopeToCallerAsync(context.User, application);
        return await service.CreateApplication(application);
    }

    [Authorize(Policy = "CanAccessStudentDetails")]
    [McpServerTool, Description("Updates the details of an existing application.")]
    public static async Task<string> UpdateApplicationDetails(IApplicationService service, StudentAccess access, RequestContext<CallToolRequestParams> context,
        [Description("The new application details.")] ApplicationCreateDto update,
        [Description("The application number to update.")] int id)
    {
        await access.RequireOwnApplicationAsync(context.User, id);
        await access.ScopeToCallerAsync(context.User, update);
        await service.UpdateApplicationDetails(update, id);
        return $"Application {id} details updated successfully.";
    }

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description(
        "Updates the status of an application. Use exactly \"Accepted\" or \"Rejected\" (case-sensitive) — " +
        "these are the status values the system queries on.")]
    public static async Task<string> UpdateApplicationStatus(IApplicationService service,
        [Description("The new status. Status must be exactly \"Accepted\" or \"Rejected\".")] ApplicationUpdateStatusDto update,
        [Description("The application number to update.")] int id)
    {
        await service.UpdateApplicationStatus(update, id);
        return $"Application {id} status updated successfully.";
    }

    [Authorize(Policy = "CanAccessAcceptedApplications")]
    [McpServerTool, Description("Assigns (or changes) the room for an application. An application with a room number counts as 'assigned'.")]
    public static async Task<string> UpdateRoomNo(IApplicationService service,
        [Description("The room assignment for the application.")] ApplicationUpdateRoomDto update,
        [Description("The application number to update.")] int id)
    {
        await service.UpdateRoomNo(update, id);
        return $"Application {id} room assignment updated successfully.";
    }

    [Authorize(Policy = "CanAccessStudentDetails")]
    [McpServerTool, Description("Deletes an application.")]
    public static async Task<string> RemoveApplication(
        IApplicationService service,
        StudentAccess access,
        RequestContext<CallToolRequestParams> context,
        [Description("The application number to delete.")] int id)
    {
        await access.RequireOwnApplicationAsync(context.User, id);
        await service.RemoveApplication(id);
        return $"Application {id} removed successfully.";
    }

    /// <summary>
    /// Returns the applications the caller may see that also match every argument given.
    /// Arguments only ever narrow the result; none of them widens what the caller can see.
    /// </summary>
    private static async Task<List<ApplicationDto>> GetVisibleApplicationsAsync(
        IApplicationService service, StudentAccess access, ClaimsPrincipal caller, int? id, string? regNo, string? filter)
    {
        // Student is checked first, so holding a second role never widens a student's view.
        Func<ApplicationDto, bool> canSee;
        string? studentRegNo = null;
        if (caller.IsInRole("Student"))
        {
            var ownRegNo = await access.GetOwnRegNoAsync(caller);
            if (string.IsNullOrWhiteSpace(ownRegNo))
                throw new McpException("Access denied: add your student details before viewing applications.");

            studentRegNo = ownRegNo;
            canSee = a => IsOwnedBy(a, ownRegNo);
        }
        else if (caller.IsInRole("Admin") || caller.IsInRole("Housekeeper"))
            canSee = _ => true;
        else if (caller.IsInRole("Matron"))
            canSee = a => a.Status == "Accepted" || a.RoomNo != null;
        else
            return [];

        // Some chat clients send 0 or "" for an argument they mean to leave out.
        int? wantedId = id > 0 ? id : null;
        string? wantedRegNo = string.IsNullOrWhiteSpace(regNo) ? null : regNo.Trim().Replace("%2F", "/");

        List<ApplicationDto> applications;
        if (wantedId is { } applicationNo)
            applications = await service.GetApplication(applicationNo) is { } match ? [match] : [];
        else if ((studentRegNo ?? wantedRegNo) is { } owner)
            applications = await service.GetUserApplications(owner);
        else
            applications = await service.GetApplications();

        Func<ApplicationDto, bool> matchesFilter = filter?.Trim().ToLowerInvariant() switch
        {
            "accepted" => a => a.Status == "Accepted",
            "rejected" => a => a.Status == "Rejected",
            "assigned" => a => a.RoomNo != null,
            _ => _ => true,
        };

        return applications
            .Where(canSee)
            .Where(a => wantedRegNo is null || IsOwnedBy(a, wantedRegNo))
            .Where(matchesFilter)
            .ToList();
    }

    private static bool IsOwnedBy(ApplicationDto application, string regNo)
        => string.Equals(application.RegistrationNo, regNo, StringComparison.OrdinalIgnoreCase);
}
