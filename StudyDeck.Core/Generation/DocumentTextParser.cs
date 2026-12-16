using System.Text;
using System.Text.RegularExpressions;
using StudyDeck.Interfaces;
using UglyToad.PdfPig;

namespace StudyDeck.Generation;

/// <summary>Извлекает и нормализует текст из .txt и PDF с текстовым слоем.</summary>
public sealed class DocumentTextParser : IDocumentParser
{
    public const string EmptyFileMessage =
        "Файл пуст. Карточки не созданы.";

    public const string NoTextMessage =
        "Не удалось извлечь текст. Нужен текстовый файл или PDF с текстовым слоем. Карточки не созданы.";

    public const string UnsupportedMessage =
        "Нужен файл .txt или PDF с текстовым слоем.";

    private static readonly Regex HyphenBreak = new(@"(?<=\p{L})-\n(?=\p{L})", RegexOptions.Compiled);
    private static readonly Regex SpaceBeforeBreak = new(@"[ \t]+\n", RegexOptions.Compiled);
    private static readonly Regex ExtraBreaks = new(@"\n{3,}", RegexOptions.Compiled);
    private static readonly Regex ExtraSpaces = new(@"[ \t]{2,}", RegexOptions.Compiled);

    static DocumentTextParser()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public async Task<DocumentParseResult> ParseAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        await using var memory = new MemoryStream();
        await content.CopyToAsync(memory, cancellationToken);
        if (memory.Length == 0)
        {
            return DocumentParseResult.Fail(EmptyFileMessage);
        }

        memory.Position = 0;
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        string raw;
        if (extension == ".pdf" || StartsWithPdfHeader(memory))
        {
            raw = ExtractPdf(memory);
        }
        else if (extension is ".txt" or "")
        {
            raw = DecodeText(memory.ToArray());
        }
        else
        {
            return DocumentParseResult.Fail(UnsupportedMessage);
        }

        var text = Normalize(raw);
        return string.IsNullOrWhiteSpace(text)
            ? DocumentParseResult.Fail(NoTextMessage)
            : DocumentParseResult.Success(text);
    }

    public static string Normalize(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var text = raw.Replace("\r\n", "\n").Replace('\r', '\n').Trim().TrimStart('\uFEFF');
        text = HyphenBreak.Replace(text, string.Empty);
        text = SpaceBeforeBreak.Replace(text, "\n");
        text = ExtraBreaks.Replace(text, "\n\n");
        text = ExtraSpaces.Replace(text, " ");
        return text.Trim();
    }

    private static string ExtractPdf(MemoryStream memory)
    {
        try
        {
            memory.Position = 0;
            using var document = PdfDocument.Open(memory);
            var builder = new StringBuilder();
            foreach (var page in document.GetPages())
            {
                builder.AppendLine(page.Text);
            }

            return builder.ToString();
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    private static string DecodeText(byte[] bytes)
    {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            return utf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(bytes);
        }
    }

    private static bool StartsWithPdfHeader(MemoryStream memory)
    {
        if (memory.Length < 4)
        {
            return false;
        }

        memory.Position = 0;
        var header = new byte[4];
        var read = memory.Read(header, 0, 4);
        memory.Position = 0;
        return read == 4 && header[0] == (byte)'%' && header[1] == (byte)'P' && header[2] == (byte)'D' && header[3] == (byte)'F';
    }
}
