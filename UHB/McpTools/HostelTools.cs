using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using UHB.Application.Dtos.Hostel;
using UHB.Application.Usecases.Hostels;

namespace UHB.McpTools;

[McpServerToolType]
public static class HostelTools
{
    [Authorize(Policy = "CanAccessEverything")]
    [McpServerTool, Description("Gets hostels. If an id is provided, returns a list containing only that hostel; otherwise returns all hostels.")]
    public static async Task<List<HostelDto>> GetHostels(
        IHostelService service,
        [Description("Optional hostel id. Omit to list all hostels.")] string? id = null)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            var hostel = await service.GetHostel(id);
            return hostel is null ? [] : [hostel];
        }

        return await service.GetHostels();
    }

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description("Creates a new hostel and returns the created hostel.")]
    public static async Task<HostelDto> CreateHostel(
        IHostelService service,
        [Description("The hostel details to create.")] HostelCreateDto hostel)
        => await service.CreateHostel(hostel);

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description("Updates the details of an existing hostel.")]
    public static async Task<string> UpdateHostel(
        IHostelService service,
        [Description("The new hostel details.")] HostelCreateDto hostel,
        [Description("The id of the hostel to update.")] string id)
    {
        await service.UpdateHostel(hostel, id);
        return $"Hostel '{id}' updated successfully.";
    }

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description("Deletes a hostel.")]
    public static async Task<string> RemoveHostel(
        IHostelService service,
        [Description("The id of the hostel to delete.")] string id)
    {
        await service.RemoveHostel(id);
        return $"Hostel '{id}' removed successfully.";
    }
}
