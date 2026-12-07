using System.Net;
using System.Text.RegularExpressions;

namespace BuscadorLibrosSrMomo5000;

/// <summary>Buscador público de una librería online.</summary>
public sealed record StoreDefinition(
    string Key,
    string Name,
    string Template,
    bool Manual = false
);

/// <summary>Enlace de búsqueda de un libro dentro de una librería.</summary>
public sealed record StoreLink(StoreDefinition Store, string Url);

public enum StoreStatus
{
    Found,
    NotFound,
    ManualCheck,
    LinkOnly,
    Error,
}

/// <summary>Resultado de comprobar una librería.</summary>
public sealed record StoreCheckResult(
    StoreLink Link,
    StoreStatus Status,
    string Detail = ""
)
{
    public string Label => Status switch
    {
        StoreStatus.Found => "✓ Encontrado",
        StoreStatus.NotFound => "· Sin resultados",
        StoreStatus.ManualCheck => "? Comprobar en la web",
        StoreStatus.LinkOnly => "→ Solo enlace",
        _ => "! No se pudo comprobar",
    };
}

/// <summary>Búsqueda del libro en las principales librerías online.</summary>
public static class BookStores
{
    private static readonly StoreDefinition[] Definitions =
    {
        new("libroscc", "Libros.cc (editorial)", "{buy}"),
        new(
            "todostuslibros",
            "Todos tus libros (CEGAL)",
            "https://www.todostuslibros.com/busquedas?keyword={query}"
        ),
        new(
            "agapea",
            "Agapea",
            "https://www.agapea.com/buscar/buscador.php?texto={query}"
        ),
        new(
            "casadellibro",
            "Casa del Libro",
            "https://www.casadellibro.com/?query={query}",
            Manual: true
        ),
        new(
            "iberlibro",
            "Iberlibro",
            "https://www.iberlibro.com/servlet/SearchResults?kn={query}&sts=t"
        ),
        new(
            "amazon",
            "Amazon.es",
            "https://www.amazon.es/s?k={query}",
            Manual: true
        ),
        new(
            "fnac",
            "FNAC",
            "https://www.fnac.es/search/?query={query}",
            Manual: true
        ),
        new(
            "elcorteingles",
            "El Corte Inglés",
            "https://www.elcorteingles.es/libros/buscar/?q={query}",
            Manual: true
        ),
        new(
            "googlebooks",
            "Google Books",
            "https://www.google.com/search?tbm=bks&q={query}",
            Manual: true
        ),
    };

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = true,
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "BuscadorLibrosSrMomo5000/1.0 "
                + "(+https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000)"
        );
        client.DefaultRequestHeaders.Accept.ParseAdd(
            "text/html,application/xhtml+xml;q=0.9,*/*;q=0.8"
        );
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(
            "es-ES,es;q=0.9,en;q=0.7"
        );
        return client;
    }

    /// <summary>Devuelve el ISBN sin guiones, espacios ni otros separadores.</summary>
    public static string IsbnDigits(string? value) =>
        Regex.Replace(value ?? "", "[^0-9Xx]", "").ToUpperInvariant();

    /// <summary>Término de búsqueda: el ISBN si existe; si no, título y autoría.</summary>
    public static string SearchTerm(Book book)
    {
        var isbn = IsbnDigits(book.Isbn);
        if (!string.IsNullOrWhiteSpace(isbn))
        {
            return isbn;
        }
        var parts = new List<string> { book.Title };
        if (book.Authors.Count > 0)
        {
            parts.Add(book.AuthorsText);
        }
        return string.Join(
            " ",
            parts.Where(part => !string.IsNullOrWhiteSpace(part))
        ).Trim();
    }

    /// <summary>Enlaces de búsqueda del libro en cada librería.</summary>
    public static List<StoreLink> Links(Book book)
    {
        var query = Uri.EscapeDataString(SearchTerm(book));
        var links = new List<StoreLink>();
        foreach (var definition in Definitions)
        {
            var url = definition.Template == "{buy}"
                ? book.BuyLink
                : definition.Template.Replace(
                    "{query}",
                    query,
                    StringComparison.Ordinal
                );
            if (!string.IsNullOrWhiteSpace(url))
            {
                links.Add(new StoreLink(definition, url));
            }
        }
        return links;
    }

    /// <summary>Comprueba todas las librerías en paralelo.</summary>
    public static async Task<List<StoreCheckResult>> CheckAsync(
        Book book,
        bool verify = true,
        double timeoutSeconds = 12,
        Func<string, double, Task<(int Status, string Body)>>? fetch = null
    )
    {
        var links = Links(book);
        if (!verify)
        {
            return links
                .Select(link =>
                    link.Store.Key == "libroscc"
                        ? new StoreCheckResult(
                            link,
                            StoreStatus.Found,
                            "enlace oficial de la editorial"
                        )
                        : new StoreCheckResult(link, StoreStatus.LinkOnly, "sin comprobar")
                )
                .ToList();
        }

        var tasks = links.Select(link =>
            CheckOneAsync(book, link, timeoutSeconds, fetch)
        );
        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        return results.ToList();
    }

    private static async Task<StoreCheckResult> CheckOneAsync(
        Book book,
        StoreLink link,
        double timeoutSeconds,
        Func<string, double, Task<(int Status, string Body)>>? fetch
    )
    {
        if (link.Store.Key == "libroscc")
        {
            return new StoreCheckResult(
                link,
                StoreStatus.Found,
                "enlace oficial de la editorial"
            );
        }
        try
        {
            var (status, body) = fetch is null
                ? await FetchAsync(link.Url, timeoutSeconds).ConfigureAwait(false)
                : await fetch(link.Url, timeoutSeconds).ConfigureAwait(false);
            if (status >= 400)
            {
                return new StoreCheckResult(
                    link,
                    link.Store.Manual ? StoreStatus.ManualCheck : StoreStatus.Error,
                    $"HTTP {status}"
                );
            }
            if (TitleMatches(book.Title, VisibleText(body)))
            {
                return new StoreCheckResult(
                    link,
                    StoreStatus.Found,
                    "título localizado en la búsqueda"
                );
            }
            if (link.Store.Manual)
            {
                return new StoreCheckResult(
                    link,
                    StoreStatus.ManualCheck,
                    "requiere abrir la web"
                );
            }
            return new StoreCheckResult(
                link,
                StoreStatus.NotFound,
                "sin resultados visibles"
            );
        }
        catch (Exception ex)
        {
            return new StoreCheckResult(
                link,
                link.Store.Manual ? StoreStatus.ManualCheck : StoreStatus.Error,
                ShortMessage(ex)
            );
        }
    }

    private static async Task<(int Status, string Body)> FetchAsync(
        string url,
        double timeoutSeconds
    )
    {
        using var cancellation = new CancellationTokenSource(
            TimeSpan.FromSeconds(timeoutSeconds)
        );
        using var response = await Http.GetAsync(
                url,
                HttpCompletionOption.ResponseContentRead,
                cancellation.Token
            )
            .ConfigureAwait(false);
        var body = await response.Content
            .ReadAsStringAsync(cancellation.Token)
            .ConfigureAwait(false);
        return ((int)response.StatusCode, body);
    }

    private static string VisibleText(string html)
    {
        var text = Regex.Replace(
            html,
            @"(?is)<(script|style)\b.*?</\1>",
            " "
        );
        text = Regex.Replace(text, @"(?s)<[^>]+>", " ");
        text = WebUtility.HtmlDecode(text);
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private static bool TitleMatches(string bookTitle, string pageText)
    {
        var title = MomoClient.Normalize(bookTitle);
        var page = MomoClient.Normalize(pageText);
        if (title.Length < 4)
        {
            return false;
        }
        if (page.Contains(title, StringComparison.Ordinal))
        {
            return true;
        }
        if (title.Length >= 12)
        {
            var probe = title[..Math.Max(12, Math.Min(40, title.Length))];
            return page.Contains(probe, StringComparison.Ordinal);
        }
        return false;
    }

    private static string ShortMessage(Exception exception)
    {
        var message = exception.Message.Trim();
        return message.Length <= 120 ? message : message[..117] + "...";
    }
}
