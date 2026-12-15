using System.Security.Cryptography;
using System.Text;

namespace BPlay.Services;

/// <summary>
/// Test-only obfuscation for the Steam Web API key.
/// The AES key is embedded in the client, so this is not a security boundary.
/// </summary>
internal static class SteamApiKeyProvider
{
    private const string WrappedKey = "Lbn3TQd2W3QqKWldiFRy3vd1CtcH8bSVYJBjAGBfK/A=";
    private const string Nonce = "PTF+AcRIDFw84DyU";
    private const string CiphertextAndTag = "2fABdd4lY+fsfrAYYVdpW3dqxrI+pSHEvJnJmoKp9A+LErMOjg/jIo6X/W2oggGB";
    private static readonly byte[] AssociatedData = Encoding.UTF8.GetBytes("BPlay/SteamWebApiKey/v1");

    public static string GetKey()
    {
        byte[] key = Convert.FromBase64String(WrappedKey);
        byte[] nonce = Convert.FromBase64String(Nonce);
        byte[] payload = Convert.FromBase64String(CiphertextAndTag);
        if (payload.Length <= 16) throw new CryptographicException("Invalid encrypted Steam key payload.");

        byte[] ciphertext = payload[..^16];
        byte[] tag = payload[^16..];
        byte[] plaintext = new byte[ciphertext.Length];

        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Decrypt(nonce, ciphertext, tag, plaintext, AssociatedData);
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}