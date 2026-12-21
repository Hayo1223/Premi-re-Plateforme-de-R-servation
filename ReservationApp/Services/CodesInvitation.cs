using System.Security.Cryptography;
using System.Text;

namespace ReservationApp.Services;

public static class CodesInvitation
{
    
    public static string Generer()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    }

    
    public static string Hasher(string code)
    {
        var normalise = code.Trim().ToUpperInvariant();
        var octets = SHA256.HashData(Encoding.UTF8.GetBytes(normalise));
        return Convert.ToHexString(octets);
    }
}