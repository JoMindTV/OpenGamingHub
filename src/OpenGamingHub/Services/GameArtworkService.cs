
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

private async Task<string?> GetMicrosoftStoreArtworkUrlAsync(
    string gameTitle,
    CancellationToken cancellationToken)
{
    string requestUrl =
        "https://displaycatalog.mp.microsoft.com/v7.0/productFamilies/autosuggest" +
        "?market=DE" +
        "&languages=de-DE%2Cen-US%2Cneutral" +
        "&platformdependencyname=windows.xbox" +
        "&productFamilyNames=Games%2CApps" +
        "&query=" + Uri.EscapeDataString(gameTitle) +
        "&topProducts=10";

    try
    {
        using HttpResponseMessage response =
            await HttpClient.GetAsync(requestUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
            return null;

        await using Stream stream =
            await response.Content.ReadAsStreamAsync(cancellationToken);

        using JsonDocument document =
            await JsonDocument.ParseAsync(
                stream,
                cancellationToken: cancellationToken);

        JsonElement root = document.RootElement;

        if (!root.TryGetProperty("Results", out JsonElement results) ||
            results.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        string normalizedTitle = NormalizeArtworkTitle(gameTitle);

        string? bestProductId = null;
        int bestScore = 0;

        foreach (JsonElement group in results.EnumerateArray())
        {
            if (!group.TryGetProperty("Products", out JsonElement products) ||
                products.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement product in products.EnumerateArray())
            {
                if (!product.TryGetProperty("Title", out JsonElement titleElement) ||
                    !product.TryGetProperty("ProductId", out JsonElement idElement))
                {
                    continue;
                }

                string? title = titleElement.GetString();
                string? productId = idElement.GetString();

                if (string.IsNullOrWhiteSpace(title) ||
                    string.IsNullOrWhiteSpace(productId))
                {
                    continue;
                }

                int score = GetArtworkTitleScore(
                    normalizedTitle,
                    NormalizeArtworkTitle(title));

                if (score > bestScore)
                {
                    bestScore = score;
                    bestProductId = productId;
                }
            }
        }

        // Keine ausreichend genaue Übereinstimmung akzeptieren.
        if (bestProductId == null || bestScore < 80)
            return null;

        return await GetXboxImageUrlAsync(
            bestProductId,
            cancellationToken);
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

private static string NormalizeArtworkTitle(string title)
{
    char[] characters = title
        .ToLowerInvariant()
        .Select(character =>
            char.IsLetterOrDigit(character) ? character : ' ')
        .ToArray();

    return string.Join(
        " ",
        new string(characters).Split(
            (char[]?)null,
            StringSplitOptions.RemoveEmptyEntries));
}

private static int GetArtworkTitleScore(
    string gameTitle,
    string resultTitle)
{
    if (string.Equals(
            gameTitle,
            resultTitle,
            StringComparison.OrdinalIgnoreCase))
    {
        return 100;
    }

    string[] gameWords = gameTitle.Split(
        ' ',
        StringSplitOptions.RemoveEmptyEntries);

    string[] resultWords = resultTitle.Split(
        ' ',
        StringSplitOptions.RemoveEmptyEntries);

    if (gameWords.Length == 0 || resultWords.Length == 0)
        return 0;

    int matchingWords = gameWords.Intersect(
        resultWords,
        StringComparer.OrdinalIgnoreCase).Count();

    double ratio = (double)matchingWords /
                   Math.Max(gameWords.Length, resultWords.Length);

    return ratio >= 0.8 ? 80 : 0;
}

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
        else if (!string.IsNullOrWhiteSpace(game.XboxAppId))
        {
            string safeId = game.XboxAppId.Replace('!', '_');
            cacheName = $"xboxapp_{safeId}.img";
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

        // Xbox: Vorhandene Produkt-ID direkt verwenden.
        // Andernfalls das Spiel über den Microsoft Store suchen.
        if (!string.IsNullOrWhiteSpace(game.XboxProductId))
        {
            imageUrl = await GetXboxImageUrlAsync(
                game.XboxProductId,
                cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(game.XboxAppId))
        {
            imageUrl = await GetMicrosoftStoreArtworkUrlAsync(
                game.Title,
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

        // Microsoft Store zuerst versuchen.
        string? artworkUrl = await GetMicrosoftStoreArtworkUrlAsync(
            game.Title,
            cancellationToken);

        // Danach Steam als Fallback.
        artworkUrl ??= await GetSteamArtworkUrlAsync(
            game.Title,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(artworkUrl))
        {
            return null;
        }

        bool fallbackDownloaded = await TryDownloadImageAsync(
            artworkUrl,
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
            "https://displaycatalog.mp.microsoft.com/v7.0/products" +
            "?bigIds=" + Uri.EscapeDataString(productId) +
            "&actionFilter=Browse" +
            "&fieldsTemplate=Details" +
            "&market=DE" +
            "&languages=de-DE%2Cen-US%2Cneutral";

        try
        {
            using HttpResponseMessage response =
                await HttpClient.GetAsync(requestUrl, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return null;

            await using Stream stream =
                await response.Content.ReadAsStreamAsync(cancellationToken);

            using JsonDocument document =
                await JsonDocument.ParseAsync(
                    stream,
                    cancellationToken: cancellationToken);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("Products", out JsonElement products) ||
                products.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (JsonElement product in products.EnumerateArray())
            {
                if (!product.TryGetProperty(
                        "LocalizedProperties",
                        out JsonElement localizedProperties) ||
                    localizedProperties.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement localized in localizedProperties.EnumerateArray())
                {
                    if (!localized.TryGetProperty(
                            "Images",
                            out JsonElement images) ||
                        images.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    string? poster = null;
                    string? boxArt = null;
                    string? fallback = null;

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
                            continue;

                        string absoluteUrl = imageUri.StartsWith("//")
                            ? "https:" + imageUri
                            : imageUri;

                        switch (purpose)
                        {
                            case "Poster":
                                poster ??= absoluteUrl;
                                break;

                            case "BoxArt":
                                boxArt ??= absoluteUrl;
                                break;

                            default:
                                fallback ??= absoluteUrl;
                                break;
                        }
                    }

                    return poster ?? boxArt ?? fallback;
                }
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
}
