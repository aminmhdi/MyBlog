using System.Security.Cryptography;
using System.Text;

namespace MyBlog.Application.Stats;

public static class VisitorHasher
{
    public static string Compute(string salt, string ip, string userAgent) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}|{ip}|{userAgent}")));
}
