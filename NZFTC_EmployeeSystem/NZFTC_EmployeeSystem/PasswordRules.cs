namespace NZFTC_EmployeeSystem
{
    /// <summary>What a password has to be like when someone picks their own.</summary>
    public static class PasswordRules
    {
        public const int ShortestLength = 8;

        /// <summary>Says what is wrong with a new password, or null when it's fine.</summary>
        public static string? Problem(string current, string chosen, string repeated, string username)
        {
            if (string.IsNullOrEmpty(current))
                return "Please type the password you use now.";
            if (chosen.Length < ShortestLength || string.IsNullOrWhiteSpace(chosen))
                return $"Your new password needs to be at least {ShortestLength} characters long.";
            if (chosen == current)
                return "Your new password is the same as the one you use now.";
            if (chosen.Contains(username, System.StringComparison.OrdinalIgnoreCase))
                return "Please don't put your username in your password.";
            if (chosen != repeated)
                return "The two new passwords don't match.";
            return null;
        }
    }
}
