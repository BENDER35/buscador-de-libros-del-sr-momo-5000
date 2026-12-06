using System.Globalization;
using System.Text;

namespace BuscadorLibrosSrMomo5000;

/// <summary>Generador de PDF A4 muy sencillo basado en las fuentes base 14.</summary>
public static class PdfWriter
{
    private sealed record PdfLine(double X, double Y, string Font, int Size, string Text);

    public static void Write(Book book, string path)
    {
        var pages = Paginate(DocumentBuilder.Sections(book));
        var pageCount = pages.Count;
        var regularFont = 3 + 2 * pageCount;
        var boldFont = regularFont + 1;
        var objects = new Dictionary<int, byte[]>
        {
            [1] =
                Encoding.ASCII.GetBytes(
                    "<< /Type /Catalog /Pages 2 0 R /Lang (es-ES) "
                        + "/ViewerPreferences << /DisplayDocTitle true >> >>"
                ),
        };
        var kids = string.Join(
            " ",
            Enumerable.Range(0, pageCount).Select(index => $"{3 + 2 * index} 0 R")
        );
        objects[2] = Encoding.ASCII.GetBytes(
            $"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>"
        );

        for (var index = 0; index < pageCount; index++)
        {
            var pageId = 3 + 2 * index;
            var contentId = pageId + 1;
            objects[pageId] = Encoding.ASCII.GetBytes(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] "
                    + $"/Resources << /Font << /F1 {regularFont} 0 R /F2 {boldFont} 0 R >> >> "
                    + $"/Contents {contentId} 0 R >>"
            );
            using var stream = new MemoryStream();
            foreach (var line in pages[index])
            {
                var prefix =
                    $"BT /{line.Font} {line.Size} Tf 1 0 0 1 "
                    + $"{Number(line.X)} {Number(line.Y)} Tm (";
                var prefixBytes = Encoding.ASCII.GetBytes(prefix);
                stream.Write(prefixBytes, 0, prefixBytes.Length);
                var escaped = Escape(line.Text);
                stream.Write(escaped, 0, escaped.Length);
                var suffix = Encoding.ASCII.GetBytes(") Tj ET\n");
                stream.Write(suffix, 0, suffix.Length);
            }
            var content = stream.ToArray();
            objects[contentId] = Combine(
                Encoding.ASCII.GetBytes($"<< /Length {content.Length} >>\nstream\n"),
                content,
                Encoding.ASCII.GetBytes("\nendstream")
            );
        }

        objects[regularFont] = Encoding.ASCII.GetBytes(
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"
        );
        objects[boldFont] = Encoding.ASCII.GetBytes(
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
        );

        var maxId = objects.Keys.Max();
        using var output = File.Create(path);
        output.Write(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34, 0x0A });
        output.Write(new byte[] { 0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A });
        var offsets = new long[maxId + 1];
        for (var objectId = 1; objectId <= maxId; objectId++)
        {
            offsets[objectId] = output.Position;
            var head = Encoding.ASCII.GetBytes($"{objectId} 0 obj\n");
            output.Write(head, 0, head.Length);
            output.Write(objects[objectId], 0, objects[objectId].Length);
            var tail = Encoding.ASCII.GetBytes("\nendobj\n");
            output.Write(tail, 0, tail.Length);
        }
        var xrefPosition = output.Position;
        var xref = new StringBuilder();
        xref.Append($"xref\n0 {maxId + 1}\n");
        xref.Append("0000000000 65535 f \n");
        for (var objectId = 1; objectId <= maxId; objectId++)
        {
            xref.Append(offsets[objectId].ToString("0000000000", CultureInfo.InvariantCulture));
            xref.Append(" 00000 n \n");
        }
        xref.Append(
            $"trailer\n<< /Size {maxId + 1} /Root 1 0 R >>\n"
                + $"startxref\n{xrefPosition}\n%%EOF\n"
        );
        var xrefBytes = Encoding.ASCII.GetBytes(xref.ToString());
        output.Write(xrefBytes, 0, xrefBytes.Length);
    }

    private static List<List<PdfLine>> Paginate(IReadOnlyList<DocumentSection> rows)
    {
        var pages = new List<List<PdfLine>>();
        var current = new List<PdfLine>();
        double y = 790;
        const double left = 52;

        void NewPage()
        {
            if (current.Count > 0)
            {
                pages.Add(current);
            }
            current = new List<PdfLine>();
            y = 790;
        }

        foreach (var section in rows)
        {
            var (size, font, indent, width, gap) = section.Kind switch
            {
                "title" => (20, "F2", 0.0, 495.0, 6.0),
                "subtitle" => (12, "F1", 0.0, 495.0, 2.0),
                "meta" => (9, "F1", 0.0, 495.0, 14.0),
                "h1" => (17, "F2", 0.0, 495.0, 4.0),
                "author" => (11, "F2", 0.0, 495.0, 10.0),
                "quote" => (11, "F1", 16.0, 470.0, 12.0),
                "h2" => (13, "F2", 0.0, 495.0, 6.0),
                "kv" => (11, "F1", 8.0, 480.0, 2.0),
                "body" => (11, "F1", 0.0, 495.0, 8.0),
                "small" => (10, "F1", 0.0, 495.0, 3.0),
                "link" => (10, "F1", 0.0, 495.0, 3.0),
                _ => (11, "F1", 0.0, 495.0, 4.0),
            };
            var chars = Math.Max(12, (int)(width / (size * 0.49)));
            foreach (var line in Wrap(section.Text, chars))
            {
                if (y < 62)
                {
                    NewPage();
                }
                current.Add(new PdfLine(left + indent, y, font, size, line));
                y -= size * 1.38;
            }
            y -= gap;
        }
        if (current.Count > 0)
        {
            pages.Add(current);
        }
        return pages;
    }

    private static IEnumerable<string> Wrap(string? text, int width)
    {
        var value = (text ?? "").Replace("\t", "    ", StringComparison.Ordinal);
        foreach (var paragraph in value.Split('\n'))
        {
            if (paragraph.Trim().Length == 0)
            {
                yield return "";
                continue;
            }
            var line = new StringBuilder();
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var remaining = word;
                while (remaining.Length > width)
                {
                    if (line.Length > 0)
                    {
                        yield return line.ToString();
                        line.Clear();
                    }
                    yield return remaining[..width];
                    remaining = remaining[width..];
                }
                if (line.Length == 0)
                {
                    line.Append(remaining);
                }
                else if (line.Length + 1 + remaining.Length <= width)
                {
                    line.Append(' ').Append(remaining);
                }
                else
                {
                    yield return line.ToString();
                    line.Clear();
                    line.Append(remaining);
                }
            }
            if (line.Length > 0)
            {
                yield return line.ToString();
            }
        }
    }

    private static readonly Dictionary<char, byte> WinAnsi = new()
    {
        ['€'] = 0x80,
        ['‚'] = 0x82,
        ['ƒ'] = 0x83,
        ['„'] = 0x84,
        ['…'] = 0x85,
        ['†'] = 0x86,
        ['‡'] = 0x87,
        ['ˆ'] = 0x88,
        ['‰'] = 0x89,
        ['Š'] = 0x8A,
        ['‹'] = 0x8B,
        ['Œ'] = 0x8C,
        ['Ž'] = 0x8E,
        ['‘'] = 0x91,
        ['’'] = 0x92,
        ['“'] = 0x93,
        ['”'] = 0x94,
        ['•'] = 0x95,
        ['–'] = 0x96,
        ['—'] = 0x97,
        ['˜'] = 0x98,
        ['™'] = 0x99,
        ['š'] = 0x9A,
        ['›'] = 0x9B,
        ['œ'] = 0x9C,
        ['ž'] = 0x9E,
        ['Ÿ'] = 0x9F,
    };

    private static string PdfText(string? text)
    {
        return (text ?? "")
            .Replace("↗", "->", StringComparison.Ordinal)
            .Replace("→", "->", StringComparison.Ordinal)
            .Replace('\u00a0', ' ');
    }

    private static byte[] Escape(string? text)
    {
        var pdfValue = PdfText(text);
        var bytes = new byte[pdfValue.Length];
        for (var index = 0; index < pdfValue.Length; index++)
        {
            var character = pdfValue[index];
            if (WinAnsi.TryGetValue(character, out var mapped))
            {
                bytes[index] = mapped;
            }
            else if (character <= 0xFF)
            {
                bytes[index] = (byte)character;
            }
            else
            {
                bytes[index] = (byte)'?';
            }
        }
        using var output = new MemoryStream(bytes.Length + 8);
        foreach (var value in bytes)
        {
            switch (value)
            {
                case (byte)'\\':
                    output.WriteByte((byte)'\\');
                    output.WriteByte((byte)'\\');
                    break;
                case (byte)'(':
                    output.WriteByte((byte)'\\');
                    output.WriteByte((byte)'(');
                    break;
                case (byte)')':
                    output.WriteByte((byte)'\\');
                    output.WriteByte((byte)')');
                    break;
                default:
                    output.WriteByte(value);
                    break;
            }
        }
        return output.ToArray();
    }

    private static string Number(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static byte[] Combine(params byte[][] parts)
    {
        var length = parts.Sum(part => part.Length);
        var result = new byte[length];
        var offset = 0;
        foreach (var part in parts)
        {
            Buffer.BlockCopy(part, 0, result, offset, part.Length);
            offset += part.Length;
        }
        return result;
    }
}
