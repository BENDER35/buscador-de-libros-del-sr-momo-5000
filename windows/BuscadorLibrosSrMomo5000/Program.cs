using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace BuscadorLibrosSrMomo5000;

public static class Program
{
    private sealed class Options
    {
        public string? Query { get; set; }
        public string? Format { get; set; }
        public int? Select { get; set; }
        public string Output { get; set; } = "documentos";
        public int Limit { get; set; } = 20;
        public bool Buy { get; set; }
        public bool Stores { get; set; }
        public bool NoCheck { get; set; }
        public bool Refresh { get; set; }
        public bool SelfTest { get; set; }
        public bool ShowHelp { get; set; }
        public bool ShowVersion { get; set; }
    }

    public static async Task<int> Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch (Exception)
        {
            // Algunas consolas antiguas no permiten cambiar la codificación.
        }

        Options options;
        try
        {
            options = ParseArgs(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine("Error: " + ex.Message);
            Console.Error.WriteLine("Usa --help para ver la ayuda.");
            return 1;
        }

        if (options.ShowHelp)
        {
            PrintHelp();
            return 0;
        }
        if (options.ShowVersion)
        {
            Console.WriteLine($"{AppInfo.Name} {AppInfo.Version}");
            return 0;
        }
        if (options.SelfTest)
        {
            return await SelfTestAsync().ConfigureAwait(false);
        }

        List<Book> books;
        try
        {
            books = await MomoClient.LoadCatalogAsync(options.Refresh).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error al cargar el catálogo: {ex.Message}");
            return 1;
        }

        if (string.IsNullOrWhiteSpace(options.Query))
        {
            return await InteractiveAsync(books, options.Output).ConfigureAwait(false);
        }

        var results = MomoClient.SearchBooks(books, options.Query, Math.Max(1, options.Limit));
        if (results.Count == 0)
        {
            Console.Error.WriteLine($"No se han encontrado libros para «{options.Query}».");
            return 2;
        }

        if (options.Select is null && options.Format is null && !options.Buy && !options.Stores)
        {
            Console.WriteLine($"Resultados para «{options.Query}» ({results.Count}):\n");
            for (var index = 0; index < results.Count; index++)
            {
                PrintBook(results[index], index + 1);
            }
            Console.WriteLine("\nUsa --select N y --format pdf|docx|odt|all para guardar la ficha.");
            Console.WriteLine("Usa --buy para abrir el enlace de compra.");
            Console.WriteLine("Usa --stores para buscar el libro en otras librerías online.");
            return 0;
        }

        var selected = options.Select ?? 1;
        if (selected < 1 || selected > results.Count)
        {
            Console.Error.WriteLine($"El número seleccionado debe estar entre 1 y {results.Count}.");
            return 1;
        }

        var book = results[selected - 1];
        try
        {
            book = await MomoClient.FetchDetailAsync(book).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Aviso: no se pudo cargar la ficha completa ({ex.Message}).");
        }

        PrintDetail(book);
        if (!string.IsNullOrWhiteSpace(options.Format))
        {
            try
            {
                var paths = DocumentBuilder.Save(book, options.Format!, options.Output);
                Console.WriteLine("\nDocumentos guardados:");
                foreach (var path in paths)
                {
                    Console.WriteLine("  " + path);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error al guardar la ficha: {ex.Message}");
                return 1;
            }
        }
        if (options.Stores)
        {
            if (!options.NoCheck)
            {
                Console.WriteLine("\nComprobando librerías online...");
            }
            var storeResults = await BookStores
                .CheckAsync(book, verify: !options.NoCheck)
                .ConfigureAwait(false);
            PrintStores(book, storeResults);
        }
        if (options.Buy)
        {
            OpenBuy(book);
        }
        return 0;
    }

    private static Options ParseArgs(string[] args)
    {
        var options = new Options();
        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            string NextValue()
            {
                if (index + 1 >= args.Length)
                {
                    throw new ArgumentException($"Falta el valor de {argument}.");
                }
                return args[++index];
            }

            switch (argument)
            {
                case "-h":
                case "--help":
                    options.ShowHelp = true;
                    break;
                case "--version":
                    options.ShowVersion = true;
                    break;
                case "-q":
                case "--query":
                    options.Query = NextValue();
                    break;
                case "-f":
                case "--format":
                    options.Format = NextValue().ToLowerInvariant();
                    break;
                case "-s":
                case "--select":
                    options.Select = ParseInt(NextValue(), "select");
                    break;
                case "-o":
                case "--output":
                    options.Output = NextValue();
                    break;
                case "--limit":
                    options.Limit = ParseInt(NextValue(), "limit");
                    break;
                case "--buy":
                    options.Buy = true;
                    break;
                case "--stores":
                case "--tiendas":
                    options.Stores = true;
                    break;
                case "--no-check":
                    options.NoCheck = true;
                    break;
                case "--refresh":
                    options.Refresh = true;
                    break;
                case "--selftest":
                    options.SelfTest = true;
                    break;
                default:
                    throw new ArgumentException($"Opción desconocida: {argument}");
            }
        }
        if (options.Format is not null
            && options.Format is not ("pdf" or "docx" or "odt" or "all"))
        {
            throw new ArgumentException(
                $"Formato no válido: {options.Format}. Usa pdf, docx, odt o all."
            );
        }
        return options;
    }

    private static int ParseInt(string value, string name)
    {
        if (int.TryParse(value, out var number))
        {
            return number;
        }
        throw new ArgumentException($"El valor de --{name} debe ser un número entero.");
    }

    private static void PrintHelp()
    {
        Console.WriteLine(
            $"""
            {AppInfo.Name} {AppInfo.Version}

            Busca libros en www.mrmomo.es, guarda su ficha en PDF, DOCX u ODT
            y abre el enlace de compra.

            Uso:
              Buscador de Libros del Sr Momo 5000 [opciones]

            Opciones:
              -q, --query TEXTO       palabra, título, autor o ISBN a buscar
              -f, --format FORMATO    pdf, docx, odt o all
              -s, --select N          número de resultado (1, 2, 3...)
              -o, --output CARPETA    carpeta de salida (por defecto: documentos)
                  --limit N           máximo de resultados (por defecto: 20)
                  --buy               abre el enlace de compra del libro
                  --stores, --tiendas busca el libro en otras librerías online
                  --no-check          con --stores, no comprueba la disponibilidad
                  --refresh           ignora la caché del catálogo
                  --selftest          ejecuta una autocomprobación
                  --version           muestra la versión
              -h, --help              muestra esta ayuda

            Ejemplos:
              "Buscador de Libros del Sr Momo 5000"
              "Buscador de Libros del Sr Momo 5000" -q "momo"
              "Buscador de Libros del Sr Momo 5000" -q "ministerio" -s 1 -f all
              "Buscador de Libros del Sr Momo 5000" -q "ministerio" -s 1 --buy
              "Buscador de Libros del Sr Momo 5000" -q "ministerio" -s 1 --stores
            """
        );
    }

    private static void PrintBook(Book book, int? number = null)
    {
        var prefix = number is null ? "" : $"[{number}] ";
        var year = book.Year is null ? "" : $" ({book.Year})";
        Console.WriteLine($"{prefix}{book.Title}{year}");
        Console.WriteLine($"    {book.AuthorsText}");
        var extra = new List<string>();
        if (!string.IsNullOrWhiteSpace(book.Collection))
        {
            extra.Add(book.Collection!);
        }
        if (!string.IsNullOrWhiteSpace(book.Isbn))
        {
            extra.Add("ISBN " + book.Isbn);
        }
        if (!string.IsNullOrWhiteSpace(book.Price))
        {
            extra.Add(book.Price);
        }
        if (extra.Count > 0)
        {
            Console.WriteLine("    " + string.Join(" · ", extra));
        }
    }

    private static void PrintDetail(Book book)
    {
        Console.WriteLine();
        Console.WriteLine(new string('=', 72));
        Console.WriteLine(book.Title);
        Console.WriteLine(new string('=', 72));
        Console.WriteLine($"Autoría: {book.AuthorsText}");
        foreach (var (label, value) in new (string, string?)[]
        {
            ("Colección", book.Collection),
            ("Clasificación", book.Classification),
            ("Año", book.Year?.ToString()),
            ("Páginas", book.Pages?.ToString()),
            ("Encuadernación", book.Binding),
            ("Tamaño", book.Size),
            ("ISBN", book.Isbn),
            ("Precio", book.Price),
        })
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                Console.WriteLine($"{label}: {value}");
            }
        }
        if (!string.IsNullOrWhiteSpace(book.Review))
        {
            Console.WriteLine($"\n{book.Review}");
        }
        if (!string.IsNullOrWhiteSpace(book.Synopsis))
        {
            Console.WriteLine("\nSinopsis:");
            Console.WriteLine(WrapForConsole(book.Synopsis, 88));
        }
        Console.WriteLine($"\nWeb: {book.WebLink}");
        if (!string.IsNullOrWhiteSpace(book.BuyLink))
        {
            Console.WriteLine($"Comprar: {book.BuyLink}");
        }
    }

    private static string WrapForConsole(string text, int width)
    {
        var builder = new StringBuilder();
        foreach (var paragraph in text.Split('\n'))
        {
            if (paragraph.Length == 0)
            {
                builder.AppendLine();
                continue;
            }
            var line = new StringBuilder();
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length == 0)
                {
                    line.Append(word);
                }
                else if (line.Length + 1 + word.Length <= width)
                {
                    line.Append(' ').Append(word);
                }
                else
                {
                    builder.AppendLine(line.ToString());
                    line.Clear();
                    line.Append(word);
                }
            }
            if (line.Length > 0)
            {
                builder.AppendLine(line.ToString());
            }
        }
        return builder.ToString().TrimEnd();
    }

    private static bool OpenBuy(Book book)
    {
        if (string.IsNullOrWhiteSpace(book.BuyLink))
        {
            Console.Error.WriteLine("Este libro no tiene enlace de compra disponible.");
            return false;
        }
        return OpenUrl(book.BuyLink, "enlace de compra");
    }

    private static bool OpenUrl(string url, string label = "")
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            Console.Error.WriteLine("No hay enlace disponible.");
            return false;
        }
        var description = string.IsNullOrWhiteSpace(label) ? "enlace" : label;
        Console.WriteLine($"Abriendo {description}: {url}");
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"No se pudo abrir el navegador: {ex.Message}");
            return false;
        }
    }

    private static void PrintStores(Book book, List<StoreCheckResult> results)
    {
        Console.WriteLine();
        Console.WriteLine($"Librerías online para «{book.Title}»");
        var isbn = BookStores.IsbnDigits(book.Isbn);
        if (isbn.Length > 0)
        {
            Console.WriteLine($"ISBN {isbn}");
        }
        Console.WriteLine(new string('-', 72));
        for (var index = 0; index < results.Count; index++)
        {
            var result = results[index];
            Console.WriteLine($"[{index + 1}] {result.Link.Store.Name} — {result.Label}");
            Console.WriteLine($"    {result.Link.Url}");
            if (
                !string.IsNullOrWhiteSpace(result.Detail)
                && result.Status is not (StoreStatus.Found or StoreStatus.NotFound)
            )
            {
                Console.WriteLine($"    ({result.Detail})");
            }
        }
        var found = results.Count(result => result.Status == StoreStatus.Found);
        Console.WriteLine(new string('-', 72));
        Console.WriteLine(
            $"{found} de {results.Count} librerías muestran el libro en su buscador. "
                + "Confirma siempre precio, edición y disponibilidad en la tienda."
        );
    }

    private static void OpenStorePrompt(List<StoreCheckResult> results)
    {
        if (results.Count == 0)
        {
            return;
        }
        while (true)
        {
            Console.Write(
                "Abre una librería por número, «a» para todas o 0 para volver: "
            );
            var raw = Console.ReadLine();
            if (raw is null)
            {
                return;
            }
            var choice = raw.Trim().ToLowerInvariant();
            if (choice is "0" or "")
            {
                return;
            }
            if (choice is "a" or "todas" or "all")
            {
                var opened = 0;
                foreach (
                    var result in results.Where(result =>
                        result.Status is StoreStatus.Found or StoreStatus.ManualCheck
                    )
                )
                {
                    if (OpenUrl(result.Link.Url, result.Link.Store.Name))
                    {
                        opened++;
                    }
                }
                if (opened == 0)
                {
                    Console.WriteLine("No hay enlaces que abrir.");
                }
                return;
            }
            if (
                !int.TryParse(choice, out var index)
                || index < 1
                || index > results.Count
            )
            {
                Console.WriteLine("Número no válido.");
                continue;
            }
            var selected = results[index - 1];
            OpenUrl(selected.Link.Url, selected.Link.Store.Name);
            return;
        }
    }

    private static async Task<int> InteractiveAsync(List<Book> books, string outputDirectory)
    {
        Console.WriteLine($"\n{AppInfo.Name} v{AppInfo.Version}");
        Console.WriteLine("Catálogo cargado. Escribe una palabra, título, autor o ISBN.");
        Console.WriteLine("Comandos: /q para salir.\n");
        while (true)
        {
            Console.Write("Buscar: ");
            var query = Console.ReadLine();
            if (query is null || query.Trim().ToLowerInvariant() is "/q" or "q" or "salir" or "exit")
            {
                Console.WriteLine();
                return 0;
            }
            query = query.Trim();
            if (query.Length == 0)
            {
                continue;
            }
            var results = MomoClient.SearchBooks(books, query);
            if (results.Count == 0)
            {
                Console.WriteLine("No se han encontrado libros. Prueba con otra palabra.\n");
                continue;
            }
            Console.WriteLine();
            for (var index = 0; index < results.Count; index++)
            {
                PrintBook(results[index], index + 1);
            }
            Console.WriteLine("\n0. Nueva búsqueda");
            Console.Write("Elige un número: ");
            var raw = Console.ReadLine();
            if (raw is null || raw.Trim() is "0" or "")
            {
                continue;
            }
            if (!int.TryParse(raw, out var selected) || selected < 1 || selected > results.Count)
            {
                Console.WriteLine("Número no válido.\n");
                continue;
            }

            var book = results[selected - 1];
            Console.WriteLine("\nCargando ficha...");
            try
            {
                book = await MomoClient.FetchDetailAsync(book).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Aviso: no se pudo cargar la ficha completa ({ex.Message}).");
            }
            PrintDetail(book);
            while (true)
            {
                Console.WriteLine("\n1. Guardar en PDF");
                Console.WriteLine("2. Guardar en DOCX");
                Console.WriteLine("3. Guardar en ODT");
                Console.WriteLine("4. Guardar en los tres formatos");
                Console.WriteLine("5. Comprar el libro (abrir enlace oficial)");
                Console.WriteLine("6. Buscar en más librerías (dónde comprarlo)");
                Console.WriteLine("0. Volver");
                Console.Write("Opción: ");
                var option = Console.ReadLine();
                if (option is null || option.Trim() == "0")
                {
                    break;
                }
                if (option.Trim() == "5")
                {
                    OpenBuy(book);
                    continue;
                }
                if (option.Trim() == "6")
                {
                    Console.WriteLine("\nComprobando librerías online...");
                    var storeResults = await BookStores
                        .CheckAsync(book)
                        .ConfigureAwait(false);
                    PrintStores(book, storeResults);
                    OpenStorePrompt(storeResults);
                    continue;
                }
                var format = option.Trim() switch
                {
                    "1" => "pdf",
                    "2" => "docx",
                    "3" => "odt",
                    "4" => "all",
                    _ => null,
                };
                if (format is null)
                {
                    Console.WriteLine("Opción no válida.");
                    continue;
                }
                try
                {
                    var paths = DocumentBuilder.Save(book, format, outputDirectory);
                    Console.WriteLine("Guardado:");
                    foreach (var path in paths)
                    {
                        Console.WriteLine("  " + path);
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Error al guardar: {ex.Message}");
                }
            }
        }
    }

    private static Book SampleBook() =>
        new()
        {
            Slug = "El-ministerio-de-libros",
            Title = "El ministerio de los libros",
            Authors = new List<string> { "Alycia Alba" },
            Year = 2026,
            Collection = "Narrativa Juvenil",
            Classification = "FANTASÍA",
            Pages = 508,
            Isbn = "9791387817220",
            Synopsis =
                "¿Alguna vez te has preguntado de dónde nacen los libros? "
                + "No son solo papel y tinta: cada uno es una ventana, una puerta, un espejo.",
            Review = "“Cuando la literatura agoniza, comienza la mayor de las aventuras.”",
            Price = "21,95 €",
            BuyUrl = "https://libros.cc/El-ministerio-de-libros.htm?isbn=9791387817220",
            Binding = "Tapa Blanda",
            Size = "152 × 228 mm",
        };

    private static async Task<int> SelfTestAsync()
    {
        var failures = new List<string>();
        var temp = Path.Combine(Path.GetTempPath(), "momo5000-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(temp);
            var book = SampleBook();
            var storeLinks = BookStores.Links(book);
            if (storeLinks.Count < 8)
            {
                failures.Add($"Se esperaban al menos 8 librerías y hay {storeLinks.Count}");
            }
            if (!storeLinks.Any(link => link.Url.Contains("isbn=9791387817220")))
            {
                failures.Add("Los enlaces de librerías no incluyen el ISBN del libro");
            }
            var paths = DocumentBuilder.Save(book, "all", temp);
            foreach (var path in paths)
            {
                if (!File.Exists(path) || new FileInfo(path).Length < 200)
                {
                    failures.Add("Archivo vacío o demasiado pequeño: " + Path.GetFileName(path));
                }
            }
            var pdf = Path.Combine(temp, DocumentBuilder.SafeFileName(book.Title) + ".pdf");
            var pdfBytes = File.ReadAllBytes(pdf);
            if (!pdfBytes.Take(5).SequenceEqual(Encoding.ASCII.GetBytes("%PDF-")))
            {
                failures.Add("El PDF no tiene cabecera %PDF-");
            }
            var longBook = SampleBook();
            longBook.Synopsis = string.Join(
                "\n\n",
                Enumerable.Repeat(
                    "Párrafo de prueba con acentos: áéíóú ñ ¿¡ € “comillas” … ×.",
                    120
                )
            );
            var longPdf = Path.Combine(temp, "prueba_larga.pdf");
            PdfWriter.Write(longBook, longPdf);
            var pdfText = Encoding.Latin1.GetString(File.ReadAllBytes(longPdf));
            var pageMatch = Regex.Match(
                pdfText,
                @"/Type /Pages /Kids \[.*?\] /Count (\d+)",
                RegexOptions.Singleline
            );
            if (!pageMatch.Success || int.Parse(pageMatch.Groups[1].Value) < 2)
            {
                failures.Add("El PDF largo no se ha dividido en varias páginas");
            }
            var docx = Path.Combine(temp, DocumentBuilder.SafeFileName(book.Title) + ".docx");
            using (var archive = ZipFile.OpenRead(docx))
            {
                if (archive.GetEntry("word/document.xml") is null)
                {
                    failures.Add("El DOCX no contiene word/document.xml");
                }
            }
            var odt = Path.Combine(temp, DocumentBuilder.SafeFileName(book.Title) + ".odt");
            using (var archive = ZipFile.OpenRead(odt))
            {
                if (archive.Entries.Count == 0 || archive.Entries[0].FullName != "mimetype")
                {
                    failures.Add("El ODT no tiene mimetype como primera entrada");
                }
                if (archive.GetEntry("content.xml") is null)
                {
                    failures.Add("El ODT no contiene content.xml");
                }
            }
        }
        catch (Exception ex)
        {
            failures.Add("Error generando documentos: " + ex.Message);
        }

        try
        {
            var books = await MomoClient.LoadCatalogAsync(forceRefresh: true).ConfigureAwait(false);
            if (books.Count < 100)
            {
                failures.Add($"Catálogo inesperadamente pequeño: {books.Count} libros");
            }
            var results = MomoClient.SearchBooks(books, "ministerio", 5);
            if (!results.Any(item => MomoClient.Normalize(item.Title).Contains("ministerio")))
            {
                failures.Add("La búsqueda en vivo de 'ministerio' no devolvió el libro esperado");
            }
            if (results.Count > 0)
            {
                var detail = await MomoClient.FetchDetailAsync(results[0]).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(detail.Isbn) || string.IsNullOrWhiteSpace(detail.BuyLink))
                {
                    failures.Add("La ficha de detalle no incluye ISBN o enlace de compra");
                }
            }
        }
        catch (Exception ex)
        {
            failures.Add("Error comprobando la web: " + ex.Message);
        }
        finally
        {
            try
            {
                Directory.Delete(temp, recursive: true);
            }
            catch (Exception)
            {
                // Limpieza best-effort.
            }
        }

        if (failures.Count > 0)
        {
            Console.Error.WriteLine("AUTOCOMPROBACIÓN: FALLÓ");
            foreach (var failure in failures)
            {
                Console.Error.WriteLine(" - " + failure);
            }
            return 1;
        }
        Console.WriteLine("AUTOCOMPROBACIÓN: OK (documentos PDF/DOCX/ODT y web de Mr. Momo)");
        return 0;
    }
}
