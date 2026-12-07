using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

sealed class Operator : IdentityUser
{
    public string Alias { get; set; } = "";
    public byte[]? TotpSecret { get; set; }
    public long LastTotpStep { get; set; } = -1;
}

sealed class OperatorDatabase(DbContextOptions<OperatorDatabase> options) : IdentityDbContext<Operator>(options);

sealed class TotpVault(byte[] key)
{
    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public byte[] Encrypt(byte[] secret)
    {
        byte[] output = new byte[28 + secret.Length];
        RandomNumberGenerator.Fill(output.AsSpan(0, 12));
        using var cipher = new AesGcm(key, 16);
        cipher.Encrypt(output.AsSpan(0, 12), secret, output.AsSpan(28), output.AsSpan(12, 16));
        return output;
    }

    public byte[] Decrypt(byte[] encrypted)
    {
        byte[] result = new byte[encrypted.Length - 28];
        using var cipher = new AesGcm(key, 16);
        cipher.Decrypt(encrypted.AsSpan(0, 12), encrypted.AsSpan(28), encrypted.AsSpan(12, 16), result);
        return result;
    }

    public static string Display(byte[] bytes)
    {
        int buffer = 0, bits = 0;
        var result = new System.Text.StringBuilder();
        foreach (byte value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                result.Append(Alphabet[(buffer >> bits) & 31]);
            }
        }
        if (bits > 0) result.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return result.ToString();
    }

    public static long? Match(byte[] secret, string input, DateTimeOffset now)
    {
        if (input.Length != 6 || !input.All(char.IsAsciiDigit)) return null;
        long current = now.ToUnixTimeSeconds() / 30;
        Span<byte> moving = stackalloc byte[8];
        foreach (long step in new[] { current, current - 1, current + 1 })
        {
            BinaryPrimitives.WriteInt64BigEndian(moving, step);
            byte[] digest = HMACSHA1.HashData(secret, moving);
            int offset = digest[^1] & 15;
            int code = (BinaryPrimitives.ReadInt32BigEndian(digest.AsSpan(offset, 4)) & int.MaxValue) % 1_000_000;
            if (CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(code.ToString("D6")), System.Text.Encoding.ASCII.GetBytes(input)))
                return step;
        }
        return null;
    }
}
