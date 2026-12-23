using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Data
{
    // Who is signed in. The activity log needs to know who made each change.
    public static class Session
    {
        public static User? Current { get; set; }
    }
}
