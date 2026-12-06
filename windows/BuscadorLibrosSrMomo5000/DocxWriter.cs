using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace BuscadorLibrosSrMomo5000;

/// <summary>Generador de documentos Word (.docx) sin dependencias externas.</summary>
public static class DocxWriter
{
    public static void Write(Book book, string path)
    {
        var rows = DocumentBuilder.Sections(book);
        var buyLink = book.BuyLink;
        var paragraphs = new List<string>();

        foreach (var section in rows)
        {
            switch (section.Kind)
            {
                case "title":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:pStyle w:val=\"Title\"/></w:pPr>"
                            + Runs(section.Text, bold: true, size: 40, color: "1F4E79")
                            + "</w:p>"
                    );
                    break;
                case "subtitle":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:pStyle w:val=\"Subtitle\"/></w:pPr>"
                            + Runs(section.Text, size: 26, color: "555555")
                            + "</w:p>"
                    );
                    break;
                case "meta":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:spacing w:after=\"240\"/></w:pPr>"
                            + Runs(section.Text, size: 18, color: "666666")
                            + "</w:p>"
                    );
                    break;
                case "h1":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:pStyle w:val=\"Heading1\"/></w:pPr>"
                            + Runs(section.Text, bold: true, size: 32, color: "1F4E79")
                            + "</w:p>"
                    );
                    break;
                case "h2":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:pStyle w:val=\"Heading2\"/></w:pPr>"
                            + Runs(section.Text, bold: true, size: 26, color: "2E75B6")
                            + "</w:p>"
                    );
                    break;
                case "author":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:spacing w:after=\"120\"/></w:pPr>"
                            + Runs(section.Text, bold: true, size: 22, color: "333333")
                            + "</w:p>"
                    );
                    break;
                case "quote":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:ind w:left=\"567\" w:right=\"567\"/>"
                            + "<w:spacing w:before=\"120\" w:after=\"200\"/></w:pPr>"
                            + Runs(section.Text, size: 22, color: "555555")
                            + "</w:p>"
                    );
                    break;
                case "kv":
                    var colon = section.Text.IndexOf(": ", StringComparison.Ordinal);
                    var label = colon >= 0 ? section.Text[..(colon + 2)] : section.Text;
                    var value = colon >= 0 ? section.Text[(colon + 2)..] : "";
                    paragraphs.Add(
                        "<w:p><w:pPr><w:spacing w:after=\"60\"/></w:pPr>"
                            + Runs(label, bold: true, size: 21)
                            + Runs(value, size: 21)
                            + "</w:p>"
                    );
                    break;
                case "link" when !string.IsNullOrWhiteSpace(buyLink):
                    paragraphs.Add(
                        "<w:p><w:pPr><w:spacing w:after=\"120\"/></w:pPr>"
                            + "<w:hyperlink r:id=\"rIdBuy\">"
                            + Runs(section.Text, bold: true, size: 22, color: "0563C1")
                            + "</w:hyperlink></w:p>"
                    );
                    break;
                case "small":
                    paragraphs.Add(
                        "<w:p><w:pPr><w:spacing w:after=\"80\"/></w:pPr>"
                            + Runs(section.Text, size: 17, color: "666666")
                            + "</w:p>"
                    );
                    break;
                default:
                    paragraphs.Add(
                        "<w:p><w:pPr><w:spacing w:after=\"160\"/></w:pPr>"
                            + Runs(section.Text, size: 21)
                            + "</w:p>"
                    );
                    break;
            }
        }

        var documentXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" "
            + "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">"
            + "<w:body>"
            + string.Concat(paragraphs)
            + "<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/>"
            + "<w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1134\" "
            + "w:header=\"708\" w:footer=\"708\" w:gutter=\"0\"/></w:sectPr>"
            + "</w:body></w:document>";

        const string stylesXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<w:styles xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">"
            + "<w:docDefaults><w:rPrDefault><w:rPr>"
            + "<w:rFonts w:ascii=\"Calibri\" w:hAnsi=\"Calibri\" w:eastAsia=\"Calibri\" w:cs=\"Calibri\"/>"
            + "<w:sz w:val=\"21\"/><w:szCs w:val=\"21\"/><w:lang w:val=\"es-ES\"/>"
            + "</w:rPr></w:rPrDefault><w:pPrDefault><w:pPr>"
            + "<w:spacing w:after=\"120\" w:line=\"276\" w:lineRule=\"auto\"/>"
            + "</w:pPr></w:pPrDefault></w:docDefaults>"
            + "<w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"Normal\">"
            + "<w:name w:val=\"Normal\"/><w:qFormat/></w:style>"
            + "<w:style w:type=\"paragraph\" w:styleId=\"Title\"><w:name w:val=\"Title\"/>"
            + "<w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
            + "<w:pPr><w:spacing w:after=\"120\"/></w:pPr></w:style>"
            + "<w:style w:type=\"paragraph\" w:styleId=\"Subtitle\"><w:name w:val=\"Subtitle\"/>"
            + "<w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/></w:style>"
            + "<w:style w:type=\"paragraph\" w:styleId=\"Heading1\"><w:name w:val=\"heading 1\"/>"
            + "<w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
            + "<w:pPr><w:keepNext/><w:spacing w:before=\"360\" w:after=\"160\"/>"
            + "<w:outlineLvl w:val=\"0\"/></w:pPr></w:style>"
            + "<w:style w:type=\"paragraph\" w:styleId=\"Heading2\"><w:name w:val=\"heading 2\"/>"
            + "<w:basedOn w:val=\"Normal\"/><w:next w:val=\"Normal\"/><w:qFormat/>"
            + "<w:pPr><w:keepNext/><w:spacing w:before=\"240\" w:after=\"120\"/>"
            + "<w:outlineLvl w:val=\"1\"/></w:pPr></w:style>"
            + "</w:styles>";

        var relsXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rIdStyles\" "
            + "Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" "
            + "Target=\"styles.xml\"/>";
        if (!string.IsNullOrWhiteSpace(buyLink))
        {
            relsXml +=
                "<Relationship Id=\"rIdBuy\" "
                + "Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink\" "
                + $"Target=\"{DocumentBuilder.Xml(buyLink)}\" TargetMode=\"External\"/>";
        }
        relsXml += "</Relationships>";

        const string rootRels =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + "<Relationship Id=\"rId1\" "
            + "Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" "
            + "Target=\"word/document.xml\"/>"
            + "<Relationship Id=\"rId2\" "
            + "Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" "
            + "Target=\"docProps/core.xml\"/>"
            + "<Relationship Id=\"rId3\" "
            + "Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties\" "
            + "Target=\"docProps/app.xml\"/>"
            + "</Relationships>";

        const string contentTypes =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
            + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>"
            + "<Default Extension=\"xml\" ContentType=\"application/xml\"/>"
            + "<Override PartName=\"/word/document.xml\" "
            + "ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>"
            + "<Override PartName=\"/word/styles.xml\" "
            + "ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>"
            + "<Override PartName=\"/docProps/core.xml\" "
            + "ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>"
            + "<Override PartName=\"/docProps/app.xml\" "
            + "ContentType=\"application/vnd.openxmlformats-officedocument.extended-properties+xml\"/>"
            + "</Types>";

        var now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var coreXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<cp:coreProperties "
            + "xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" "
            + "xmlns:dc=\"http://purl.org/dc/elements/1.1/\" "
            + "xmlns:dcterms=\"http://purl.org/dc/terms/\" "
            + "xmlns:dcmitype=\"http://purl.org/dc/dcmitype/\" "
            + "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">"
            + $"<dc:title>{DocumentBuilder.Xml(book.Title)}</dc:title>"
            + $"<dc:creator>{DocumentBuilder.Xml(book.AuthorsText)}</dc:creator>"
            + $"<cp:lastModifiedBy>{DocumentBuilder.Xml(AppInfo.Name)}</cp:lastModifiedBy>"
            + $"<dcterms:created xsi:type=\"dcterms:W3CDTF\">{now}</dcterms:created>"
            + $"<dcterms:modified xsi:type=\"dcterms:W3CDTF\">{now}</dcterms:modified>"
            + "</cp:coreProperties>";

        var appXml =
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
            + "<Properties xmlns=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\" "
            + "xmlns:vt=\"http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes\">"
            + $"<Application>{DocumentBuilder.Xml(AppInfo.Name)}</Application>"
            + "<DocSecurity>0</DocSecurity><ScaleCrop>false</ScaleCrop>"
            + $"<Company>{DocumentBuilder.Xml(AppInfo.Name)}</Company>"
            + "<LinksUpToDate>false</LinksUpToDate><SharedDoc>false</SharedDoc>"
            + "<HyperlinksChanged>false</HyperlinksChanged><AppVersion>1.0</AppVersion>"
            + "</Properties>";

        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        AddEntry(archive, "[Content_Types].xml", contentTypes);
        AddEntry(archive, "_rels/.rels", rootRels);
        AddEntry(archive, "word/document.xml", documentXml);
        AddEntry(archive, "word/styles.xml", stylesXml);
        AddEntry(archive, "word/_rels/document.xml.rels", relsXml);
        AddEntry(archive, "docProps/core.xml", coreXml);
        AddEntry(archive, "docProps/app.xml", appXml);
    }

    private static string Runs(
        string? text,
        bool bold = false,
        int? size = null,
        string? color = null
    )
    {
        var properties = new StringBuilder();
        if (bold)
        {
            properties.Append("<w:b/>");
        }
        if (color is not null)
        {
            properties.Append($"<w:color w:val=\"{color}\"/>");
        }
        if (size is not null)
        {
            properties.Append($"<w:sz w:val=\"{size}\"/><w:szCs w:val=\"{size}\"/>");
        }
        var runProperties = properties.Length > 0 ? $"<w:rPr>{properties}</w:rPr>" : "";
        var result = new StringBuilder();
        var lines = (text ?? "").Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0)
            {
                result.Append("<w:br/>");
            }
            result.Append("<w:r>")
                .Append(runProperties)
                .Append("<w:t xml:space=\"preserve\">")
                .Append(DocumentBuilder.Xml(lines[index]))
                .Append("</w:t></w:r>");
        }
        return result.ToString();
    }

    private static void AddEntry(ZipArchive archive, string name, string content)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }
}
