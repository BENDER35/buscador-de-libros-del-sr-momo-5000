using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BuscadorLibrosSrMomo5000;

/// <summary>Cliente de lectura del catálogo público de www.mrmomo.es.</summary>
public static class MomoClient
{
    public const string BaseUrl = "https://www.mrmomo.es";
    public const string CatalogUrl = BaseUrl + "/catalogo";
    public const string UserAgent =
        "BuscadorLibrosSrMomo5000/1.0 (+https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000)";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(6);
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(40) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        client.DefaultRequestHeaders.Accept.ParseAdd(
            "text/html,application/xhtml+xml,application/json;q=0.9,*/*;q=0.8"
        );
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("es-ES,es;q=0.9,en;q=0.7");
        return client;
    }

    private static async Task<string> GetStringAsync(string url, CancellationToken cancellationToken)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var response = await Http.GetAsync(url, cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (attempt < 3)
            {
                last = ex;
                await Task.Delay(700 * attempt, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }
        throw new InvalidOperationException($"No se pudo descargar {url}: {last?.Message}", last);
    }

    public static string CachePath()
    {
        var xdg = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
        string baseDir;
        if (!string.IsNullOrWhiteSpace(xdg))
        {
            baseDir = xdg!;
        }
        else
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            baseDir = string.IsNullOrWhiteSpace(local)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache")
                : local;
        }
        return Path.Combine(baseDir, "buscador-momo5000", "catalogo.json");
    }

    private sealed class CatalogCache
    {
        public double FetchedAt { get; set; }
        public List<Book> Books { get; set; } = new();
    }

    public static async Task<List<Book>> LoadCatalogAsync(
        bool forceRefresh,
        CancellationToken cancellationToken = default
    )
    {
        var cachePath = CachePath();
        if (!forceRefresh && File.Exists(cachePath))
        {
            try
            {
                var cached = JsonSerializer.Deserialize<CatalogCache>(
                    await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false)
                );
                if (cached is { Books.Count: > 0 })
                {
                    var age = DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeSeconds((long)cached.FetchedAt);
                    if (age < CacheTtl)
                    {
                        return cached.Books;
                    }
                }
            }
            catch (Exception)
            {
                // Una caché dañada no debe impedir la búsqueda: se ignora.
            }
        }

        try
        {
            var html = await GetStringAsync(CatalogUrl, cancellationToken).ConfigureAwait(false);
            var books = ParseCatalogHtml(html);
            try
            {
                var directory = Path.GetDirectoryName(cachePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                var payload = new CatalogCache
                {
                    FetchedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    Books = books,
                };
                await File.WriteAllTextAsync(
                    cachePath,
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    cancellationToken
                ).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // La caché es opcional.
            }
            return books;
        }
        catch (Exception)
        {
            if (File.Exists(cachePath))
            {
                try
                {
                    var cached = JsonSerializer.Deserialize<CatalogCache>(
                        await File.ReadAllTextAsync(cachePath, cancellationToken).ConfigureAwait(false)
                    );
                    if (cached is { Books.Count: > 0 })
                    {
                        Console.Error.WriteLine(
                            "Aviso: no se pudo actualizar el catálogo; se usa la copia local."
                        );
                        return cached.Books;
                    }
                }
                catch (Exception)
                {
                    // Se propaga el error original.
                }
            }
            throw;
        }
    }

    private static string RscPayload(string html)
    {
        var parts = new StringBuilder();
        foreach (Match match in Regex.Matches(
            html,
            """self\.__next_f\.push\((\[.*?\])\)</script>""",
            RegexOptions.Singleline
        ))
        {
            try
            {
                using var document = JsonDocument.Parse(match.Groups[1].Value);
                var root = document.RootElement;
                if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() >= 2)
                {
                    var value = root[1];
                    if (value.ValueKind == JsonValueKind.String)
                    {
                        parts.Append(value.GetString());
                    }
                }
            }
            catch (JsonException)
            {
                // Un fragmento dañado no invalida el resto.
            }
        }
        return parts.ToString();
    }

    public static List<Book> ParseCatalogHtml(string html)
    {
        var rsc = RscPayload(html);
        const string marker = "\"books\":[";
        var pos = rsc.IndexOf(marker, StringComparison.Ordinal);
        if (pos < 0)
        {
            throw new InvalidOperationException(
                "La página del catálogo no contiene la lista de libros esperada. "
                + "Puede que Mr. Momo haya cambiado su web."
            );
        }
        var start = pos + marker.Length - 1;
        var depth = 0;
        var inString = false;
        var escaped = false;
        var end = -1;
        for (var i = start; i < rsc.Length; i++)
        {
            var character = rsc[i];
            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == '"')
                {
                    inString = false;
                }
            }
            else if (character == '"')
            {
                inString = true;
            }
            else if (character == '[')
            {
                depth++;
            }
            else if (character == ']')
            {
                depth--;
                if (depth == 0)
                {
                    end = i + 1;
                    break;
                }
            }
        }
        if (end < 0)
        {
            throw new InvalidOperationException("No se pudo delimitar la lista de libros del catálogo.");
        }
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var books = JsonSerializer.Deserialize<List<Book>>(rsc[start..end], options) ?? new List<Book>();
        books = books.Where(book => !string.IsNullOrWhiteSpace(book.Slug)).ToList();
        foreach (var book in books)
        {
            book.Title = string.IsNullOrWhiteSpace(book.Title) ? "(Sin título)" : book.Title.Trim();
            book.Authors = book.Authors
                .Where(author => !string.IsNullOrWhiteSpace(author))
                .Select(author => author.Trim())
                .ToList();
        }
        if (books.Count == 0)
        {
            throw new InvalidOperationException(
                "El catálogo se descargó, pero no se encontró ningún libro."
            );
        }
        return books;
    }

    public static async Task<Book> FetchDetailAsync(
        Book book,
        CancellationToken cancellationToken = default
    )
    {
        var html = await GetStringAsync(book.WebLink, cancellationToken).ConfigureAwait(false);
        return ParseDetailHtml(html, book);
    }

    public static Book ParseDetailHtml(string html, Book book)
    {
        var enriched = book.Clone();
        enriched.DetailUrl = book.WebLink;

        var title = CleanHtml(First(html, """<h1[^>]*class="[^"]*detail-title[^"]*"[^>]*>(.*?)</h1>"""));
        if (!string.IsNullOrWhiteSpace(title))
        {
            enriched.Title = title;
        }

        var author = CleanHtml(First(html, """<a[^>]*class="detail-author"[^>]*>(.*?)</a>"""));
        author = Regex.Replace(author, @"^\s*por\s+", "", RegexOptions.IgnoreCase).Trim();
        if (!string.IsNullOrWhiteSpace(author))
        {
            enriched.Authors = new List<string> { author };
        }

        enriched.Review = CleanHtml(
            First(html, """<p[^>]*class="[^"]*detail-review[^"]*"[^>]*>(.*?)</p>""")
        );
        enriched.Synopsis = CleanHtml(
            First(html, """<div[^>]*class="[^"]*detail-synopsis[^"]*"[^>]*>(.*?)</div>""")
        );

        var cover = First(
            html,
            @"<div[^>]*class=""[^""]*detail-cover[^""]*""[^>]*>.*?<img[^>]*src=""([^""]+)"""
        );
        if (!string.IsNullOrWhiteSpace(cover))
        {
            enriched.Cover = WebUtility.HtmlDecode(cover);
        }

        var buy = Regex.Match(
            html,
            """<a[^>]*class="[^"]*detail-buy[^"]*"[^>]*href="([^"]+)"[^>]*>(.*?)</a>""",
            RegexOptions.Singleline | RegexOptions.IgnoreCase
        );
        if (buy.Success)
        {
            enriched.BuyUrl = WebUtility.HtmlDecode(buy.Groups[1].Value).Trim();
            var buyText = CleanHtml(buy.Groups[2].Value);
            var price = Regex.Match(buyText, @"([0-9][0-9.,]*\s*€)");
            if (price.Success)
            {
                enriched.Price = price.Groups[1].Value.Trim();
            }
        }

        var specsBlock = First(
            html,
            """<div[^>]*class="[^"]*detail-specs[^"]*"[^>]*>(.*?)</section>"""
        );
        foreach (Match match in Regex.Matches(
            specsBlock,
            """<dt[^>]*>(.*?)</dt>\s*<dd[^>]*>(.*?)</dd>""",
            RegexOptions.Singleline | RegexOptions.IgnoreCase
        ))
        {
            var key = CleanHtml(match.Groups[1].Value).ToLowerInvariant();
            var value = CleanHtml(match.Groups[2].Value);
            switch (key)
            {
                case "colección":
                    enriched.Collection = value;
                    break;
                case "clasificación":
                    enriched.Classification = value;
                    break;
                case "año":
                    if (int.TryParse(value, out var year))
                    {
                        enriched.Year = year;
                    }
                    break;
                case "páginas":
                    if (int.TryParse(value, out var pages))
                    {
                        enriched.Pages = pages;
                    }
                    break;
                case "encuadernación":
                    enriched.Binding = value;
                    break;
                case "tamaño":
                    enriched.Size = value;
                    break;
                case "isbn":
                    enriched.Isbn = value;
                    break;
            }
        }
        if (string.IsNullOrWhiteSpace(enriched.Price))
        {
            enriched.Price = "Consultar en la web";
        }
        return enriched;
    }

    private static string First(string text, string pattern)
    {
        var match = Regex.Match(text, pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : "";
    }

    private static string CleanHtml(string fragment)
    {
        if (string.IsNullOrWhiteSpace(fragment))
        {
            return "";
        }
        fragment = Regex.Replace(fragment, "<!--.*?-->", "", RegexOptions.Singleline);
        fragment = Regex.Replace(fragment, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
        fragment = Regex.Replace(fragment, @"</p\s*>", "\n\n", RegexOptions.IgnoreCase);
        fragment = Regex.Replace(fragment, @"</div\s*>", "\n", RegexOptions.IgnoreCase);
        fragment = Regex.Replace(fragment, "<[^>]+>", "", RegexOptions.Singleline);
        fragment = WebUtility.HtmlDecode(fragment).Replace('\u00a0', ' ');
        var lines = fragment
            .Split('\n')
            .Select(line => Regex.Replace(line, @"[ \t]+", " ").Trim());
        var text = string.Join("\n", lines);
        text = Regex.Replace(text, @"\n{3,}", "\n\n");
        return text.Trim();
    }

    public static string Normalize(object? value)
    {
        var text = value?.ToString() ?? "";
        var decomposed = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }
        return Regex.Replace(builder.ToString().ToLowerInvariant(), @"\s+", " ").Trim();
    }

    public static List<Book> SearchBooks(IEnumerable<Book> books, string query, int limit = 20)
    {
        var queryNorm = Normalize(query);
        if (string.IsNullOrWhiteSpace(queryNorm))
        {
            return books.Take(limit).ToList();
        }
        var tokens = queryNorm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var scored = new List<(int Score, string Title, Book Book)>();
        foreach (var book in books)
        {
            var title = Normalize(book.Title);
            var authors = Normalize(book.AuthorsText);
            var fields = new[]
            {
                title,
                authors,
                Normalize(book.Collection),
                Normalize(book.Classification),
                Normalize(book.Isbn),
                Normalize(book.Year),
                Normalize(book.Slug.Replace('-', ' ')),
            };
            var haystack = string.Join(" | ", fields);
            if (tokens.Any(token => !haystack.Contains(token, StringComparison.Ordinal)))
            {
                continue;
            }
            var score = 0;
            if (title == queryNorm)
            {
                score += 200;
            }
            if (title.StartsWith(queryNorm, StringComparison.Ordinal))
            {
                score += 100;
            }
            if (title.Contains(queryNorm, StringComparison.Ordinal))
            {
                score += 60;
            }
            if (authors.Contains(queryNorm, StringComparison.Ordinal))
            {
                score += 35;
            }
            foreach (var token in tokens)
            {
                if (title.Contains(token, StringComparison.Ordinal))
                {
                    score += 12;
                }
                if (authors.Contains(token, StringComparison.Ordinal))
                {
                    score += 6;
                }
            }
            scored.Add((score, title, book));
        }
        return scored
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Title, StringComparer.Ordinal)
            .ThenByDescending(item => item.Book.Year)
            .Take(Math.Max(1, limit))
            .Select(item => item.Book)
            .ToList();
    }
}
