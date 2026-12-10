using System.Security.Cryptography;
using System.Text;
using GymPilates.Application.Abstractions.Services;

namespace GymPilates.Infrastructure.Security;

public sealed class Sha256PasswordHasher : IPasswordHasher
{
    public string GenerateSalt()
    {
        var bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToHexString(bytes);
    }

    public Task<string> HashAsync(string password, string salt)
    {
        var input = Encoding.UTF8.GetBytes($"{salt}:{password}");
        var hash = SHA256.HashData(input);
        return Task.FromResult(Convert.ToHexString(hash));
    }

    public async Task<bool> VerifyAsync(string password, string salt, string expectedHash)
    {
        var computed = await HashAsync(password, salt);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(expectedHash));
    }
}
