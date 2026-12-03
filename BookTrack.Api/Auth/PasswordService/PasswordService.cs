namespace Auth;
using Microsoft.AspNetCore.Identity;

public class PasswordService
{
    private readonly PasswordHasher<object> hasher = new();

    public string HashPassword(string plainPassword)
    {
        // Generates a random salt and embeds it in the returned base64 string
        return hasher.HashPassword(null!, plainPassword);
    }

    public bool VerifyPassword(string hashedPassword, string providedPassword)
    {
        var result = hasher.VerifyHashedPassword(null!, hashedPassword, providedPassword);

        // Returns true for Success or SuccessRehashNeeded
        return result != PasswordVerificationResult.Failed;
    }
}
