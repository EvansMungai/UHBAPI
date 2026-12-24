using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UHB.Application.Dtos.Student;
using UHB.Application.Usecases.Students;

namespace UHB.McpTools;

[McpServerToolType]
public static class StudentTools
{
    private const string RegNoDescription =
        "Student registration number, including forward slashes, e.g. 'SCT211-0001/2023'. Pass it as-is; do not URL-encode it.";

    [Authorize(Policy = "CanAccessEverything")]
    [McpServerTool, Description("Gets students. If a registration number is provided, returns a list containing only that student; otherwise returns all students.")]
    public static async Task<List<StudentDto>> GetStudents(
        IStudentService service,
        IAuthorizationService authorization,
        RequestContext<CallToolRequestParams> context,
        [Description("Optional. " + RegNoDescription + " Omit to list all students.")] string? regNo = null)
    {
        if (!string.IsNullOrWhiteSpace(regNo))
        {
            var student = await service.GetStudent(regNo);
            return student is null ? [] : [student];
        }

        // Listing every student is admin-only, matching GET /students.
        await authorization.RequirePolicyAsync(context.User, "CanAccessManagement");
        return await service.GetStudents();
    }

    [Authorize(Policy = "CanAccessStudentDetails")]
    [McpServerTool, Description("Creates a new student and returns the created student.")]
    public static async Task<StudentDto> CreateStudent(
        IStudentService service,
        [Description("The student details to create.")] StudentCreateDto student)
        => await service.CreateStudent(student);

    [Authorize(Policy = "CanAccessStudentDetails")]
    [McpServerTool, Description("Updates the details of an existing student.")]
    public static async Task<string> UpdateStudent(
        IStudentService service,
        [Description("The new student details.")] StudentCreateDto update,
        [Description(RegNoDescription)] string regNo)
    {
        await service.UpdateStudent(update, regNo);
        return $"Student '{regNo}' updated successfully.";
    }

    [Authorize(Policy = "CanAccessManagement")]
    [McpServerTool, Description("Deletes a student.")]
    public static async Task<string> RemoveStudent(
        IStudentService service,
        [Description(RegNoDescription)] string regNo)
    {
        await service.RemoveStudent(regNo);
        return $"Student '{regNo}' removed successfully.";
    }
}
