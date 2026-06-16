using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;

namespace Mayday.Services;

public class AccountPasswordService
{
    private static readonly object PasswordOwner = new();
    private readonly PasswordHasher<object> _passwordHasher = new();

    public string Hash(string password)
    {
        return _passwordHasher.HashPassword(PasswordOwner, password);
    }

    public bool Verify(string hashedPassword, string providedPassword)
    {
        try
        {
            return _passwordHasher.VerifyHashedPassword(PasswordOwner, hashedPassword, providedPassword)
                != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool IsHash(string value)
    {
        try
        {
            var payload = Convert.FromBase64String(value);
            return payload.Length > 0
                && ((payload[0] == 0x00 && payload.Length == 49)
                    || (payload[0] == 0x01 && payload.Length >= 13));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public string GenerateEmployeePassword() =>
        GeneratePassword("ABCDEFGHJKLMNPQRSTUVWXYZ", 4);

    public string GenerateCustomerPassword() =>
        GeneratePassword("ABCDEFGHJKLMNPQRSTUVWXYZ", 4);

    private static string GeneratePassword(string chars, int length)
    {
        return new string(Enumerable.Range(0, length)
            .Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)])
            .ToArray());
    }
}
