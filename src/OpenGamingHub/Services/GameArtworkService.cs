
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OpenGamingHub.Models;

namespace OpenGamingHub.Services;

public sealed class GameArtworkService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };

    private readonly string _cacheDirectory;

    public GameArtworkService()
    {
        _cacheDirectory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "OpenGamingHub",
            "GameCovers");

        Directory.CreateDirectory(_cacheDirectory);
    }

    public async Task<string?> GetCoverAsync(
        Game game,
        CancellationToken cancellationToken = default)
    {
        string? cacheName = null;
        string? imageUrl = null;

        if (game.SteamAppId.HasValue)
        {
            cacheName = $"steam_{game.SteamAppId}.img";

            imageUrl =
                $"https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/{game.SteamAppId}/library_600x900.jpg";
        }
        else if (!string.IsNullOrWhiteSpace(game.XboxProductId))
        {
            cacheName = $"xbox_{game.XboxProductId}.img";
        }
        else if (!string.IsNullOrWhiteSpace(game.EpicAppName))
        {
            cacheName = $"epic_{game.EpicAppName}.img";
            imageUrl = game.CoverUrl;
        }

        if (string.IsNullOrWhiteSpace(cacheName))
        {
            return null;
        }

        string cachePath = Path.Combine(
            _cacheDirectory,
            cacheName);

        // Vorhandenes Cover aus dem Cache verwenden.
        if (File.Exists(cachePath))
        {
            game.CoverPath = cachePath;
            return cachePath;
        }

        // Xbox-Bildadresse abrufen.
        if (!game.SteamAppId.HasValue &&
            !string.IsNullOrWhiteSpace(game.XboxProductId))
        {
            imageUrl = await GetXboxImageUrlAsync(
                game.XboxProductId,
                cancellationToken);
        }

        // Zuerst die ursprüngliche Bildquelle versuchen.
        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            bool downloaded = await TryDownloadImageAsync(
                imageUrl,
                cachePath,
                cancellationToken);

            if (downloaded)
            {
                game.CoverPath = cachePath;
                return cachePath;
            }
        }

        // Fallback: Spiel anhand des Titels bei Steam suchen.
        string? steamArtworkUrl = await GetSteamArtworkUrlAsync(
            game.Title,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(steamArtworkUrl))
        {
            return null;
        }

        bool fallbackDownloaded = await TryDownloadImageAsync(
            steamArtworkUrl,
            cachePath,
            cancellationToken);

        if (!fallbackDownloaded)
        {
            return null;
        }

        game.CoverPath = cachePath;
        return cachePath;
    }

    private async Task<string?> GetSteamArtworkUrlAsync(
        string gameTitle,
        CancellationToken cancellationToken)
    {
        string searchUrl =
            "https://store.steampowered.com/api/storesearch/" +
            "?term=" + Uri.EscapeDataString(gameTitle) +
            "&l=english&cc=US";

        try
        {
            using HttpResponseMessage response =
                await HttpClient.GetAsync(
                    searchUrl,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using Stream stream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            using JsonDocument document =
                await JsonDocument.ParseAsync(
                    stream,
                    cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty(
                    "items",
                    out JsonElement items) ||
                items.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            // Nur eine exakte Titelübereinstimmung akzeptieren.
            foreach (JsonElement item in items.EnumerateArray())
            {
                if (!item.TryGetProperty(
                        "name",
                        out JsonElement nameElement) ||
                    !item.TryGetProperty(
                        "id",
                        out JsonElement idElement))
                {
                    continue;
                }

                string? resultName = nameElement.GetString();

                if (string.IsNullOrWhiteSpace(resultName) ||
                    !string.Equals(
                        resultName.Trim(),
                        gameTitle.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!idElement.TryGetInt32(out int appId))
                {
                    continue;
                }

                return
                    $"https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/{appId}/library_600x900.jpg";
            }

            return null;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<bool> TryDownloadImageAsync(
        string imageUrl,
        string cachePath,
        CancellationToken cancellationToken)
    {
        if (imageUrl.StartsWith("//"))
        {
            imageUrl = "https:" + imageUrl;
        }

        try
        {
            using HttpResponseMessage response =
                await HttpClient.GetAsync(
                    imageUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            byte[] imageBytes =
                await response.Content.ReadAsByteArrayAsync(
                    cancellationToken);

            if (imageBytes.Length == 0)
            {
                return false;
            }

            await File.WriteAllBytesAsync(
                cachePath,
                imageBytes,
                cancellationToken);

            return true;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private async Task<string?> GetXboxImageUrlAsync(
        string productId,
        CancellationToken cancellationToken)
    {
        string requestUrl =
            "https://displaycatalog.mp.microsoft.com/v7.0/products/" +
            Uri.EscapeDataString(productId) +
            "?market=DE&languages=de-DE%2Cen-US%2Cneutral&fieldsTemplate=Details";

        try
        {
            using HttpResponseMessage response =
                await HttpClient.GetAsync(
                    requestUrl,
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using Stream stream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            using JsonDocument document =
                await JsonDocument.ParseAsync(
                    stream,
                    cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;
            JsonElement product = root;

            if (root.TryGetProperty(
                    "Product",
                    out JsonElement singleProduct))
            {
                product = singleProduct;
            }
            else if (root.TryGetProperty(
                         "Products",
                         out JsonElement products) &&
                     products.ValueKind == JsonValueKind.Array &&
                     products.GetArrayLength() > 0)
            {
                product = products[0];
            }

            if (!product.TryGetProperty(
                    "LocalizedProperties",
                    out JsonElement localizedProperties) ||
                localizedProperties.ValueKind != JsonValueKind.Array ||
                localizedProperties.GetArrayLength() == 0)
            {
                return null;
            }

            JsonElement localized = localizedProperties[0];

            if (!localized.TryGetProperty(
                    "Images",
                    out JsonElement images) ||
                images.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            string? fallbackImage = null;

            foreach (JsonElement image in images.EnumerateArray())
            {
                if (!image.TryGetProperty(
                        "ImagePurpose",
                        out JsonElement purposeElement) ||
                    !image.TryGetProperty(
                        "Uri",
                        out JsonElement uriElement))
                {
                    continue;
                }

                string? purpose = purposeElement.GetString();
                string? imageUri = uriElement.GetString();

                if (string.IsNullOrWhiteSpace(imageUri))
                {
                    continue;
                }

                string absoluteUrl = imageUri.StartsWith("//")
                    ? "https:" + imageUri
                    : imageUri;

                if (purpose is "Poster" or "BoxArt")
                {
                    return absoluteUrl;
                }

                fallbackImage ??= absoluteUrl;
            }

            return fallbackImage;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
