
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace OpenGamingHub.Services;

public static class RawgApiKeyStore
{
    private static readonly string KeyFilePath = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "OpenGamingHub",
        "Settings",
        "rawg.key");

    public static void SaveApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException(
                "Der API-Key darf nicht leer sein.",
                nameof(apiKey));
        }

        byte[] plainBytes = Encoding.UTF8.GetBytes(apiKey.Trim());

        byte[] encryptedBytes = ProtectedData.Protect(
            plainBytes,
            optionalEntropy: null,
            scope: DataProtectionScope.CurrentUser);

        string? directory = Path.GetDirectoryName(KeyFilePath);

        if (directory == null)
        {
            throw new InvalidOperationException(
                "Der Speicherpfad konnte nicht ermittelt werden.");
        }

        Directory.CreateDirectory(directory);

        File.WriteAllBytes(KeyFilePath, encryptedBytes);
    }

    public static string? GetApiKey()
    {
        if (!File.Exists(KeyFilePath))
        {
            return null;
        }

        try
        {
            byte[] encryptedBytes = File.ReadAllBytes(KeyFilePath);

            byte[] plainBytes = ProtectedData.Unprotect(
                encryptedBytes,
                optionalEntropy: null,
                scope: DataProtectionScope.CurrentUser);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    public static void DeleteApiKey()
    {
        if (File.Exists(KeyFilePath))
        {
            File.Delete(KeyFilePath);
        }
    }
}
