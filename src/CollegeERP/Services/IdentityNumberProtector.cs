using System.Security.Cryptography;
using System.Text;
using CollegeERP.Models;

namespace CollegeERP.Services;

public sealed class IdentityNumberProtector : IIdentityNumberProtector
{
    public const string Setting = "IdentityNumbers:Key";
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _encryptionKey;
    private readonly byte[] _hashKey;

    public IdentityNumberProtector(string key)
    {
        var secret = Convert.FromBase64String(key);
        _encryptionKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, KeySize, info: "identity-number-encryption"u8.ToArray());
        _hashKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, secret, KeySize, info: "identity-number-hash"u8.ToArray());
    }

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && Convert.TryFromBase64String(key, new byte[key.Length], out var length) && length == KeySize;

    public void Set(Student student, Guid institutionId, string? number)
    {
        var hash = Hash(institutionId, number);
        // Encrypting the same number again gives another text, which would look like a change in the history.
        if (hash == student.IdentityNumberHash)
        {
            return;
        }

        student.IdentityNumberHash = hash;
        student.EncryptedIdentityNumber = hash is null ? null : Encrypt(Normalize(number), institutionId);
    }

    public string? Reveal(Student student)
    {
        if (student.EncryptedIdentityNumber is null)
        {
            return null;
        }

        var data = Convert.FromBase64String(student.EncryptedIdentityNumber).AsSpan();
        var plain = new byte[data.Length - NonceSize - TagSize];
        using var aes = new AesGcm(_encryptionKey, TagSize);
        aes.Decrypt(data[..NonceSize], data[(NonceSize + TagSize)..], data.Slice(NonceSize, TagSize), plain, student.InstitutionId.ToByteArray());
        return Encoding.UTF8.GetString(plain);
    }

    public string? Mask(Student student) => Reveal(student) switch
    {
        null => null,
        // Four characters or fewer would be the whole number.
        { Length: <= 4 } => "XXXX",
        var number => "XXXX " + number[^4..]
    };

    public string? Hash(Guid institutionId, string? number)
    {
        var normalized = Normalize(number);
        return normalized.Length == 0
            ? null
            : Convert.ToHexString(HMACSHA256.HashData(_hashKey, institutionId.ToByteArray().Concat(Encoding.UTF8.GetBytes(normalized)).ToArray()));
    }

    private string Encrypt(string number, Guid institutionId)
    {
        var plain = Encoding.UTF8.GetBytes(number);
        var data = new byte[NonceSize + TagSize + plain.Length];
        var nonce = data.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_encryptionKey, TagSize);
        // Tied to the institution, so a value copied to another institution's row cannot be read.
        aes.Encrypt(nonce, plain, data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), institutionId.ToByteArray());
        return Convert.ToBase64String(data);
    }

    // "1234 5678 9012" and "1234-5678-9012" are the same number.
    private static string Normalize(string? number) =>
        string.Concat((number ?? "").Where(char.IsLetterOrDigit)).ToUpperInvariant();
}
