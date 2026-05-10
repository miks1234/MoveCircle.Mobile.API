using System.Security.Cryptography;
using System.Text;

namespace MoveCircle.Modules.Users.Application;

internal static class SessionTokenHasher
{
    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
