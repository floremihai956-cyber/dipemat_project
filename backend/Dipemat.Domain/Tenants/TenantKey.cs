using System.Buffers.Text;
using System.Security.Cryptography;

namespace Dipemat.Domain.Tenants;

public static class TenantKey
{
    /// <summary>256 bits.</summary>
    private const int Bytes = 32;

    /// <summary>
    /// A new random key, 43 URL-safe characters. It is an internal identifier, not a credential:
    /// it is never shown, logged or put in a URL.
    /// </summary>
    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));
}
