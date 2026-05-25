using System;
using System.Security.Cryptography;
using System.Text;

namespace MusicPlayer.WinForms.Services;

public static class NeteaseEncryption
{
    private static readonly byte[] EApiKey = Encoding.UTF8.GetBytes("e82ckenh8dichen8");
    
    /// <summary>
    /// 网易云 eapi 加密：MD5(url + data) → AES-ECB(Hex) 加密
    /// </summary>
    public static string EEncrypt(string url, string data)
    {
        var text = data;
        var digest = Md5Hex($"nobody{url}use{text}md5forencrypt");
        
        var plainText = $"{url}-36cd479b6b5-{text}-36cd479b6b5-{digest}";
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        
        var padded = Pkcs7Pad(plainBytes, 16);
        
        using var aes = Aes.Create();
        aes.Key = EApiKey;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        
        using var encryptor = aes.CreateEncryptor();
        var encrypted = encryptor.TransformFinalBlock(padded, 0, padded.Length);
        
        return BitConverter.ToString(encrypted).Replace("-", "");
    }
    
    private static string Md5Hex(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        using var md5 = MD5.Create();
        var hash = md5.ComputeHash(bytes);
        return BitConverter.ToString(hash).Replace("-", "").ToLower();
    }
    
    private static byte[] Pkcs7Pad(byte[] data, int blockSize)
    {
        var padLen = blockSize - (data.Length % blockSize);
        var padded = new byte[data.Length + padLen];
        Array.Copy(data, padded, data.Length);
        for (int i = data.Length; i < padded.Length; i++)
            padded[i] = (byte)padLen;
        return padded;
    }
}