using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using UHB.Application.Dtos.Application;
using UHB.Application.Dtos.Student;
using UHB.Application.Usecases.Applications;
using UHB.Application.Usecases.Students;
using UHB.Domain.Entities;
using UHB.Features.AuthenticationManagement.Services.Authentication.Token;

namespace UHB.Features.StudentManagement;

/// <summary>
/// Restricts a Student caller to their own student record and applications. Used by the REST
/// endpoints and the MCP tools. Staff, and the stdio transport (a null caller), are not restricted
/// here; their access is decided by the authorization policies.
/// </summary>
public class StudentAccess
{
    private const string Refused = "Access denied: students can only use their own records.";

    private readonly UserManager<UserDomain> _userManager;
    private readonly IStudentService _students;
    private readonly IApplicationService _applications;

    public StudentAccess(UserManager<UserDomain> userManager, IStudentService students, IApplicationService applications)
    {
        _userManager = userManager;
        _students = students;
        _applications = applications;
    }

    public static void RegisterApplicationServices(IServiceCollection services)
        => services.AddScoped<StudentAccess>();

    /// <summary>Refuses a Student naming any registration number but their own.</summary>
    public async Task RequireOwnRecordAsync(ClaimsPrincipal? caller, string regNo)
    {
        if (caller is null || !caller.IsInRole("Student"))
            return;

        if (!IsSame(await GetOwnRegNoAsync(caller), regNo))
            throw new UnauthorizedAccessException(Refused);
    }

    /// <summary>Refuses a Student touching an application that is missing or not theirs.</summary>
    public async Task RequireOwnApplicationAsync(ClaimsPrincipal? caller, int id)
    {
        if (caller is null || !caller.IsInRole("Student"))
            return;

        var application = await _applications.GetApplication(id);
        if (application is null || !IsSame(await GetOwnRegNoAsync(caller), application.RegistrationNo))
            throw new UnauthorizedAccessException(Refused);
    }

    /// <summary>
    /// Refuses a Student writing under another registration number, and fills in their own so
    /// the application always has the right owner.
    /// </summary>
    public async Task ScopeToCallerAsync(ClaimsPrincipal? caller, ApplicationCreateDto application)
    {
        if (caller is null || !caller.IsInRole("Student"))
            return;

        var ownRegNo = await GetOwnRegNoAsync(caller);
        if (string.IsNullOrWhiteSpace(ownRegNo)
            || (!string.IsNullOrWhiteSpace(application.RegistrationNo) && !IsSame(ownRegNo, application.RegistrationNo)))
            throw new UnauthorizedAccessException(Refused);

        application.RegistrationNo = ownRegNo;
    }

    /// <summary>
    /// Creates a student record. A Student with no record yet may create one, which is then linked
    /// to their account; that link is what later decides which record is theirs.
    /// </summary>
    public async Task<StudentDto> CreateStudentAsync(ClaimsPrincipal? caller, StudentCreateDto student)
    {
        if (caller is null || !caller.IsInRole("Student"))
            return await _students.CreateStudent(student);

        // Lookups read "%2F" as "/", so a number stored with it could pass for another one.
        if (student.RegNo?.Contains('%') == true)
            throw new ArgumentException("A registration number cannot contain '%'.");

        // Read from the database: a token issued before the account was linked has no number.
        UserDomain user = await FindUserAsync(caller);
        if (!string.IsNullOrWhiteSpace(user.RegNo) && !IsSame(user.RegNo, student.RegNo))
            throw new UnauthorizedAccessException(Refused);

        // Creating fails if the number already has a record, so nobody can claim another's.
        StudentDto created = await _students.CreateStudent(student);

        user.RegNo = created.RegNo;
        IdentityResult result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("The student record was created but could not be linked to the account.");

        return created;
    }

    /// <summary>
    /// The caller's registration number, or null if their account has none. The database is the
    /// fallback for a token issued before the account was linked.
    /// </summary>
    public async Task<string?> GetOwnRegNoAsync(ClaimsPrincipal caller)
        => caller.FindFirst(TokenService.RegNoClaimType)?.Value ?? (await FindUserAsync(caller)).RegNo;

    private async Task<UserDomain> FindUserAsync(ClaimsPrincipal caller)
    {
        // By name: the token's "sub" also maps to NameIdentifier, so that claim is ambiguous.
        var userName = caller.FindFirst(ClaimTypes.Name)?.Value;
        var user = userName is null ? null : await _userManager.FindByNameAsync(userName);

        return user ?? throw new UnauthorizedAccessException("Access denied: your account was not found. Log in again.");
    }

    // The same "%2F" handling as StudentService, so the value checked is the value used.
    private static bool IsSame(string? ownRegNo, string? regNo)
        => !string.IsNullOrWhiteSpace(ownRegNo)
            && string.Equals(ownRegNo, regNo?.Replace("%2F", "/"), StringComparison.OrdinalIgnoreCase);
}
