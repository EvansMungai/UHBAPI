using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using UHB.Application.Dtos.Room;
using UHB.Application.Usecases.Rooms;

namespace UHB.McpTools;

[McpServerToolType]
public static class RoomTools
{
    [Authorize(Policy = "CanAccessEverything")]
    [McpServerTool, Description("Gets rooms. If an id is provided, returns a list containing only that room; otherwise returns all rooms.")]
    public static async Task<List<RoomDto>> GetRooms(
        IRoomService service,
        [Description("Optional room id. Omit to list all rooms.")] string? id = null)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            var room = await service.GetRoom(id);
            return room is null ? [] : [room];
        }

        return await service.GetRooms();
    }

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description("Creates a new room and returns the created room.")]
    public static async Task<RoomDto> CreateRoom(
        IRoomService service,
        [Description("The room details to create.")] RoomCreateDto room)
        => await service.CreateRoom(room);

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description("Updates the details of an existing room.")]
    public static async Task<string> UpdateRoom(
        IRoomService service,
        [Description("The new room details.")] RoomCreateDto update,
        [Description("The id of the room to update.")] string id)
    {
        await service.UpdateRoom(update, id);
        return $"Room '{id}' updated successfully.";
    }

    [Authorize(Policy = "CanAccessApplications")]
    [McpServerTool, Description("Deletes a room.")]
    public static async Task<string> RemoveRoom(
        IRoomService service,
        [Description("The id of the room to delete.")] string id)
    {
        await service.RemoveRoom(id);
        return $"Room '{id}' removed successfully.";
    }
}
