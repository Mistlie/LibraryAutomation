using Library.Models;
using Microsoft.AspNetCore.Identity;

namespace Library.Services;

public class PasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password)
    {
        return _hasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password, string hash)
    {
        return _hasher.VerifyHashedPassword(
            user,
            hash,
            password)
            != PasswordVerificationResult.Failed;
    }
}