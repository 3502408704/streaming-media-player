using System;
using System.Security.Cryptography;
using System.Text;

namespace MusicPlayer.WinForms.Services;

public static class NeteaseEncryption
{
    private const string IV = "0102030405060708";
    private const string PresetKey = "0CoJUm6Qyw8W8jud";
    private const string PublicKey = "MIGfMA0GCSqGSIb3DQEBAQUAA4GNADCBiQKBgQC9fW8tDPy5eKsXxU6zj2JeojkXv5cphOFCge/s4J1GPzHvnHfRbq7Kz/lHSJYb1Ig4GqgZFLdOVuvvXpY9I5JoPcsXcBhCnPEfOBEV/VRnJmUB9jH5HmMQn5CCBlsGbKEFx+W6VJ3ZZ8tUcaaGDsmVQsSqBTIPJeV9EQtJ8oX9uQIDAQAB";
    private const string LinuxApi = "NMUSICAPI";

    public static string EEncrypt(string url, string text)
    {
        var key = CreateSecretKey(16);
        var encText = AesEncrypt(AesEncrypt(text, PresetKey), key);
        var encSecKey = RsaEncrypt(key);
        return LinuxApi + "=" + Uri.EscapeDataString(encText) + "&encSecKey=" + Uri.EscapeDataString(encSecKey) + "&url=" + Uri.EscapeDataString(url.Replace("/api/", "/eapi/"));
    }

    private static string CreateSecretKey(int length)
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        var sb = new StringBuilder(length);
        for (int i = 0; i < length; i++)
            sb.Append(chars[random.Next(chars.Length)]);
        return sb.ToString();
    }

    private static string AesEncrypt(string text, string key)
    {
        using var aes = Aes.Create();
        aes.KeySize = 128;
        aes.BlockSize = 128;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = Encoding.UTF8.GetBytes(key);
        aes.IV = Encoding.UTF8.GetBytes(IV);

        using var encryptor = aes.CreateEncryptor();
        var inputBytes = Encoding.UTF8.GetBytes(text);
        var outputBytes = encryptor.TransformFinalBlock(inputBytes, 0, inputBytes.Length);
        return Convert.ToBase64String(outputBytes);
    }

    private static string RsaEncrypt(string text)
    {
        var keyBytes = Convert.FromBase64String(PublicKey);
        using var rsa = new RSACryptoServiceProvider();
        rsa.ImportCspBlob(MakeRsaPublicKeyBlob(keyBytes));
        var bytes = Encoding.UTF8.GetBytes(text);
        var encrypted = rsa.Encrypt(bytes, false);
        return BitConverter.ToString(encrypted).Replace("-", "").ToLower();
    }

    private static byte[] MakeRsaPublicKeyBlob(byte[] derKey)
    {
        // Parse DER-encoded SubjectPublicKeyInfo and extract modulus + exponent
        int pos = 0;
        // Skip SEQUENCE header
        if (derKey[pos++] != 0x30) throw new Exception("Invalid DER");
        int seqLen = ReadDerLength(derKey, ref pos);
        // Skip AlgorithmIdentifier SEQUENCE
        if (derKey[pos++] != 0x30) throw new Exception("Invalid DER");
        int algLen = ReadDerLength(derKey, ref pos);
        pos += algLen;
        // Read BIT STRING containing the raw RSA key
        if (derKey[pos++] != 0x03) throw new Exception("Invalid DER");
        int bitLen = ReadDerLength(derKey, ref pos);
        if (derKey[pos++] != 0x00) throw new Exception("Unused bits != 0");
        // Now we have the inner SEQUENCE with modulus and exponent
        if (derKey[pos++] != 0x30) throw new Exception("Invalid DER");
        int innerLen = ReadDerLength(derKey, ref pos);
        // Modulus
        if (derKey[pos++] != 0x02) throw new Exception("Invalid DER");
        int modLen = ReadDerLength(derKey, ref pos);
        byte[] modulus = new byte[modLen];
        Array.Copy(derKey, pos, modulus, 0, modLen);
        pos += modLen;
        // Exponent
        if (derKey[pos++] != 0x02) throw new Exception("Invalid DER");
        int expLen = ReadDerLength(derKey, ref pos);
        byte[] exponent = new byte[expLen];
        Array.Copy(derKey, pos, exponent, 0, expLen);

        // Build CAPI blob: BLOBHEADER(8) + RSAPUBKEY(12) + modulus + prime1 + prime2 + ...
        // For public key: BLOBHEADER + RSAPUBKEY + modulus
        byte[] blob = new byte[8 + 12 + modulus.Length];
        // BLOBHEADER
        blob[0] = 0x06; // PUBLICKEYBLOB
        blob[1] = 0x02; // bVersion
        // reserved
        blob[4] = 0x52; // 'R'
        blob[5] = 0x53; // 'S'
        blob[6] = 0x41; // 'A'
        blob[7] = 0x31; // '1'
        // RSAPUBKEY
        BitConverter.GetBytes(0x31415352).CopyTo(blob, 8); // magic = RSA1
        BitConverter.GetBytes(modulus.Length * 8).CopyTo(blob, 12); // bitlen
        BitConverter.GetBytes(Convert.ToInt32(BitConverter.ToUInt32(exponent, 0))).CopyTo(blob, 16); // pubexp
        // modulus (big-endian -> little-endian)
        Array.Reverse(modulus);
        Array.Copy(modulus, 0, blob, 20, modulus.Length);

        return blob;
    }

    private static int ReadDerLength(byte[] data, ref int pos)
    {
        if ((data[pos] & 0x80) == 0)
            return data[pos++];
        int numOctets = data[pos++] & 0x7F;
        int len = 0;
        for (int i = 0; i < numOctets; i++)
            len = (len << 8) | data[pos++];
        return len;
    }
}
