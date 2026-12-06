using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BuscadorLibrosSrMomo5000;

public sealed record DocumentSection(string Kind, string Text);

/// <summary>Datos y utilidades comunes para PDF, DOCX y ODT.</summary>
public static class DocumentBuilder
{
    public static List<DocumentSection> Sections(Book book)
    {
        var rows = new List<DocumentSection>
        {
            new("title", AppInfo.Name),
            new("subtitle", "Ficha informativa del libro"),
            new("meta", $"Generado el {DateTime.Now:dd/MM/yyyy HH:mm} desde {MomoClient.BaseUrl}"),
            new("h1", book.Title),
            new("author", $"por {book.AuthorsText}"),
        };
        if (!string.IsNullOrWhiteSpace(book.Review))
        {
            rows.Add(new("quote", book.Review));
        }
        rows.Add(new("h2", "Datos del libro"));
        var data = new (string Label, string? Value)[]
        {
            ("Colección", book.Collection),
            ("Clasificación", book.Classification),
            ("Año", book.Year?.ToString(CultureInfo.InvariantCulture)),
            ("Páginas", book.Pages?.ToString(CultureInfo.InvariantCulture)),
            ("Encuadernación", book.Binding),
            ("Tamaño", book.Size),
            ("ISBN", book.Isbn),
            ("Precio", book.Price),
        };
        foreach (var (label, value) in data)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                rows.Add(new("kv", $"{label}: {value}"));
            }
        }
        rows.Add(new("h2", "Sinopsis"));
        rows.Add(
            new(
                "body",
                string.IsNullOrWhiteSpace(book.Synopsis)
                    ? "No disponible en la ficha de la web."
                    : book.Synopsis
            )
        );
        rows.Add(new("h2", "Comprar el libro"));
        if (!string.IsNullOrWhiteSpace(book.BuyLink))
        {
            rows.Add(new("body", "Enlace de compra directa:"));
            rows.Add(new("link", book.BuyLink));
        }
        else
        {
            rows.Add(new("body", "La web no ha facilitado un enlace de compra para este título."));
        }
        rows.Add(new("body", $"Página del libro en Mr. Momo: {book.WebLink}"));
        rows.Add(new("h2", "Fuente y aviso"));
        rows.Add(
            new(
                "small",
                "Información obtenida del catálogo público de www.mrmomo.es. "
                    + "Este documento es una ficha informativa y no reproduce el contenido "
                    + "del libro. Los precios y la disponibilidad pueden cambiar; confirma "
                    + "los datos en la página de compra."
            )
        );
        rows.Add(new("small", $"Generado por {AppInfo.Name} v{AppInfo.Version} · Licencia MIT."));
        return rows;
    }

    public static string SafeFileName(string title, int maxLength = 80)
    {
        var decomposed = title.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }
        var value = Regex.Replace(builder.ToString(), @"[^A-Za-z0-9._ -]+", "");
        value = Regex.Replace(value, @"\s+", "_").Trim(' ', '.', '_', '-');
        if (value.Length == 0)
        {
            value = "libro";
        }
        return value[..Math.Min(maxLength, value.Length)];
    }

    public static string Xml(string? value) =>
        (value ?? "")
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);

    public static List<string> Save(Book book, string format, string outputDirectory)
    {
        format = format.ToLowerInvariant();
        var formats = format == "all"
            ? new[] { "pdf", "docx", "odt" }
            : new[] { format };
        if (!new[] { "pdf", "docx", "odt" }.Contains(format) && format != "all")
        {
            throw new ArgumentException(
                $"Formato no válido: {format}. Usa pdf, docx, odt o all.",
                nameof(format)
            );
        }
        Directory.CreateDirectory(outputDirectory);
        var baseName = SafeFileName(book.Title);
        var paths = new List<string>();
        foreach (var extension in formats)
        {
            var path = Path.Combine(outputDirectory, $"{baseName}.{extension}");
            switch (extension)
            {
                case "pdf":
                    PdfWriter.Write(book, path);
                    break;
                case "docx":
                    DocxWriter.Write(book, path);
                    break;
                case "odt":
                    OdtWriter.Write(book, path);
                    break;
            }
            paths.Add(Path.GetFullPath(path));
        }
        return paths;
    }
}
