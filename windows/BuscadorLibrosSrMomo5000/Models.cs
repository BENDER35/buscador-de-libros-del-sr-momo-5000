using System.Text.Json.Serialization;

namespace BuscadorLibrosSrMomo5000;

/// <summary>Ficha de un libro del catálogo de Mr. Momo.</summary>
public sealed class Book
{
    [JsonPropertyName("slug")]
    public string Slug { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("authors")]
    public List<string> Authors { get; set; } = new();

    [JsonPropertyName("cover")]
    public string Cover { get; set; } = "";

    [JsonPropertyName("year")]
    public int? Year { get; set; }

    [JsonPropertyName("collection")]
    public string? Collection { get; set; }

    [JsonPropertyName("classification")]
    public string? Classification { get; set; }

    [JsonPropertyName("pages")]
    public int? Pages { get; set; }

    [JsonPropertyName("isbn")]
    public string Isbn { get; set; } = "";

    // Campos que se obtienen de la página de detalle.
    public string Synopsis { get; set; } = "";
    public string Review { get; set; } = "";
    public string Price { get; set; } = "";
    public string BuyUrl { get; set; } = "";
    public string DetailUrl { get; set; } = "";
    public string Binding { get; set; } = "";
    public string Size { get; set; } = "";

    [JsonIgnore]
    public string AuthorsText =>
        Authors.Count == 0 ? "Autoría no indicada" : string.Join(", ", Authors);

    [JsonIgnore]
    public string BuyLink
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(BuyUrl))
            {
                return BuyUrl;
            }
            if (!string.IsNullOrWhiteSpace(Slug) && !string.IsNullOrWhiteSpace(Isbn))
            {
                return $"https://libros.cc/{Uri.EscapeDataString(Slug)}.htm?isbn={Uri.EscapeDataString(Isbn)}";
            }
            return "";
        }
    }

    [JsonIgnore]
    public string WebLink =>
        !string.IsNullOrWhiteSpace(DetailUrl)
            ? DetailUrl
            : $"{MomoClient.BaseUrl}/libros/{Uri.EscapeDataString(Slug)}";

    public Book Clone() => (Book)MemberwiseClone();
}
