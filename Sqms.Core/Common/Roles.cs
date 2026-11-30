namespace Sqms.Core.Common;

// Role names in one place so [Authorize(Roles = ...)], the seeder and the
// services can never disagree on spelling.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Student = "Student";

    public static readonly string[] All = { Admin, Staff, Student };
}
