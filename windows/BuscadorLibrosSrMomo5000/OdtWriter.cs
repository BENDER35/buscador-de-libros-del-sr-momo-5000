using System.IO.Compression;
using System.Text;

namespace BuscadorLibrosSrMomo5000;

/// <summary>Generador de documentos OpenDocument Text (.odt) sin dependencias.</summary>
public static class OdtWriter
{
    public static void Write(Book book, string path)
    {
        var rows = DocumentBuilder.Sections(book);
        var buyLink = book.BuyLink;
        var body = new StringBuilder();

        foreach (var section in rows)
        {
            switch (section.Kind)
            {
                case "title":
                    body.Append("<text:h text:style-name=\"Title\" text:outline-level=\"1\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:h>");
                    break;
                case "subtitle":
                    body.Append("<text:p text:style-name=\"Subtitle\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:p>");
                    break;
                case "meta":
                    body.Append("<text:p text:style-name=\"Meta\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:p>");
                    break;
                case "h1":
                    body.Append("<text:h text:style-name=\"Heading_20_1\" text:outline-level=\"1\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:h>");
                    break;
                case "h2":
                    body.Append("<text:h text:style-name=\"Heading_20_2\" text:outline-level=\"2\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:h>");
                    break;
                case "author":
                    body.Append("<text:p text:style-name=\"Author\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:p>");
                    break;
                case "quote":
                    body.Append("<text:p text:style-name=\"Quote\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:p>");
                    break;
                case "kv":
                    var colon = section.Text.IndexOf(": ", StringComparison.Ordinal);
                    var label = colon >= 0 ? section.Text[..(colon + 2)] : section.Text;
                    var value = colon >= 0 ? section.Text[(colon + 2)..] : "";
                    body.Append("<text:p text:style-name=\"Data\">")
                        .Append("<text:span text:style-name=\"Bold\">")
                        .Append(OdtText(label))
                        .Append("</text:span>")
                        .Append(OdtText(value))
                        .Append("</text:p>");
                    break;
                case "link" when !string.IsNullOrWhiteSpace(buyLink):
                    body.Append("<text:p text:style-name=\"Link\">")
                        .Append("<text:a xlink:type=\"simple\" xlink:href=\"")
                        .Append(DocumentBuilder.Xml(buyLink))
                        .Append("\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:a></text:p>");
                    break;
                case "small":
                    body.Append("<text:p text:style-name=\"Small\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:p>");
                    break;
                default:
                    body.Append("<text:p text:style-name=\"Body\">")
                        .Append(OdtText(section.Text))
                        .Append("</text:p>");
                    break;
            }
        }

        var contentXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<office:document-content "
            + "xmlns:office=\"urn:oasis:names:tc:opendocument:xmlns:office:1.0\" "
            + "xmlns:text=\"urn:oasis:names:tc:opendocument:xmlns:text:1.0\" "
            + "xmlns:style=\"urn:oasis:names:tc:opendocument:xmlns:style:1.0\" "
            + "xmlns:fo=\"urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0\" "
            + "xmlns:xlink=\"http://www.w3.org/1999/xlink\" office:version=\"1.2\">"
            + "<office:automatic-styles>"
            + "<style:style style:name=\"Title\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-bottom=\"0.2in\"/>"
            + "<style:text-properties fo:font-size=\"20pt\" fo:font-weight=\"bold\" fo:color=\"#1F4E79\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Subtitle\" style:family=\"paragraph\">"
            + "<style:text-properties fo:font-size=\"12pt\" fo:color=\"#555555\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Meta\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-bottom=\"0.3in\"/>"
            + "<style:text-properties fo:font-size=\"9pt\" fo:color=\"#666666\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Heading_20_1\" style:family=\"paragraph\" "
            + "style:parent-style-name=\"Heading\">"
            + "<style:paragraph-properties fo:margin-top=\"0.35in\" fo:margin-bottom=\"0.15in\"/>"
            + "<style:text-properties fo:font-size=\"17pt\" fo:font-weight=\"bold\" fo:color=\"#1F4E79\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Heading_20_2\" style:family=\"paragraph\" "
            + "style:parent-style-name=\"Heading\">"
            + "<style:paragraph-properties fo:margin-top=\"0.25in\" fo:margin-bottom=\"0.1in\"/>"
            + "<style:text-properties fo:font-size=\"13pt\" fo:font-weight=\"bold\" fo:color=\"#2E75B6\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Author\" style:family=\"paragraph\">"
            + "<style:text-properties fo:font-size=\"11pt\" fo:font-weight=\"bold\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Quote\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-left=\"0.4in\" fo:margin-right=\"0.4in\"/>"
            + "<style:text-properties fo:font-size=\"11pt\" fo:font-style=\"italic\" fo:color=\"#555555\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Data\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-bottom=\"0.03in\"/>"
            + "<style:text-properties fo:font-size=\"11pt\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Body\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-bottom=\"0.1in\"/>"
            + "<style:text-properties fo:font-size=\"11pt\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Small\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-bottom=\"0.05in\"/>"
            + "<style:text-properties fo:font-size=\"8.5pt\" fo:color=\"#666666\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Link\" style:family=\"paragraph\">"
            + "<style:text-properties fo:font-size=\"10pt\" fo:color=\"#0563C1\" "
            + "style:text-underline-style=\"solid\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Bold\" style:family=\"text\">"
            + "<style:text-properties fo:font-weight=\"bold\"/>"
            + "</style:style>"
            + "</office:automatic-styles>"
            + "<office:body><office:text>"
            + body
            + "</office:text></office:body></office:document-content>";

        const string stylesXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<office:document-styles "
            + "xmlns:office=\"urn:oasis:names:tc:opendocument:xmlns:office:1.0\" "
            + "xmlns:style=\"urn:oasis:names:tc:opendocument:xmlns:style:1.0\" "
            + "xmlns:fo=\"urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0\" "
            + "office:version=\"1.2\">"
            + "<office:styles>"
            + "<style:style style:name=\"Standard\" style:family=\"paragraph\">"
            + "<style:paragraph-properties fo:margin-bottom=\"0.1in\"/>"
            + "<style:text-properties fo:font-size=\"11pt\" fo:font-family=\"Liberation Serif\"/>"
            + "</style:style>"
            + "<style:style style:name=\"Heading\" style:family=\"paragraph\" "
            + "style:parent-style-name=\"Standard\">"
            + "<style:paragraph-properties fo:keep-with-next=\"always\"/>"
            + "<style:text-properties fo:font-weight=\"bold\"/>"
            + "</style:style>"
            + "</office:styles>"
            + "<office:automatic-styles/>"
            + "<office:master-styles>"
            + "<style:master-page style:name=\"Standard\" style:page-layout-name=\"Mpm1\"/>"
            + "</office:master-styles>"
            + "</office:document-styles>";

        var metaXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<office:document-meta "
            + "xmlns:office=\"urn:oasis:names:tc:opendocument:xmlns:office:1.0\" "
            + "xmlns:meta=\"urn:oasis:names:tc:opendocument:xmlns:meta:1.0\" "
            + "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" office:version=\"1.2\">"
            + "<office:meta>"
            + $"<dc:title>{DocumentBuilder.Xml(book.Title)}</dc:title>"
            + $"<dc:creator>{DocumentBuilder.Xml(book.AuthorsText)}</dc:creator>"
            + $"<meta:generator>{DocumentBuilder.Xml(AppInfo.Name)} {AppInfo.Version}</meta:generator>"
            + $"<dc:description>Ficha informativa generada desde {MomoClient.BaseUrl}</dc:description>"
            + "</office:meta></office:document-meta>";

        const string settingsXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<office:document-settings "
            + "xmlns:office=\"urn:oasis:names:tc:opendocument:xmlns:office:1.0\" "
            + "xmlns:config=\"urn:oasis:names:tc:opendocument:xmlns:config:1.0\" "
            + "office:version=\"1.2\"><office:settings>"
            + "<config:config-item-set config:name=\"ooo:view-settings\">"
            + "<config:config-item config:name=\"ViewAreaTop\" config:type=\"long\">0</config:config-item>"
            + "<config:config-item config:name=\"ViewAreaLeft\" config:type=\"long\">0</config:config-item>"
            + "<config:config-item config:name=\"ViewAreaWidth\" config:type=\"long\">20000</config:config-item>"
            + "<config:config-item config:name=\"ViewAreaHeight\" config:type=\"long\">20000</config:config-item>"
            + "</config:config-item-set></office:settings></office:document-settings>";

        const string manifestXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<manifest:manifest "
            + "xmlns:manifest=\"urn:oasis:names:tc:opendocument:xmlns:manifest:1.0\" "
            + "manifest:version=\"1.2\">"
            + "<manifest:file-entry manifest:full-path=\"/\" manifest:version=\"1.2\" "
            + "manifest:media-type=\"application/vnd.oasis.opendocument.text\"/>"
            + "<manifest:file-entry manifest:full-path=\"content.xml\" manifest:media-type=\"text/xml\"/>"
            + "<manifest:file-entry manifest:full-path=\"styles.xml\" manifest:media-type=\"text/xml\"/>"
            + "<manifest:file-entry manifest:full-path=\"meta.xml\" manifest:media-type=\"text/xml\"/>"
            + "<manifest:file-entry manifest:full-path=\"settings.xml\" manifest:media-type=\"text/xml\"/>"
            + "</manifest:manifest>";

        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        var mimetype = archive.CreateEntry("mimetype", CompressionLevel.NoCompression);
        using (var stream = mimetype.Open())
        {
            var bytes = Encoding.ASCII.GetBytes("application/vnd.oasis.opendocument.text");
            stream.Write(bytes, 0, bytes.Length);
        }
        AddEntry(archive, "content.xml", contentXml);
        AddEntry(archive, "styles.xml", stylesXml);
        AddEntry(archive, "meta.xml", metaXml);
        AddEntry(archive, "settings.xml", settingsXml);
        AddEntry(archive, "META-INF/manifest.xml", manifestXml);
    }

    private static string OdtText(string? text) =>
        DocumentBuilder.Xml(text).Replace("\n", "<text:line-break/>", StringComparison.Ordinal);

    private static void AddEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }
}
