using Microsoft.AspNetCore.Identity;

namespace AndtrWeb.Models;

public class AppUser
{
    public string Username { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Role { get; init; } = "";             // Customer | Employee
    public string PasswordHash { get; set; } = "";
}

// Temporary in-memory accounts (replace with the database later)
public static class UserStore
{
    private static readonly PasswordHasher<AppUser> Hasher = new();

    private static readonly List<AppUser> Users = new()
    {
        Create("Chaudhry", "Chad", "Customer", "1234"),
        Create("Akhsha", "A", "Customer", "5678"),
        Create("Henri", "H(ANDtr)", "Employee", "0000"),
    };

    private static AppUser Create(string username, string displayName, string role, string password)
    {
        var user = new AppUser { Username = username, DisplayName = displayName, Role = role };
        user.PasswordHash = Hasher.HashPassword(user, password);
        return user;
    }

    public static AppUser? Validate(string username, string password)
    {
        var user = Users.FirstOrDefault(u => u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null) return null;
        return Hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed
            ? null
            : user;
    }
}