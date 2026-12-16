using System.Text;
using StudyDeck.Domain;
using StudyDeck.Generation;
using StudyDeck.Services;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace StudyDeck.Tests;

public class ImportTests
{
    private readonly DocumentTextParser _parser = new();
    private readonly ImportService _import = new(new DocumentTextParser(), new ClozeQuestionGenerator());

    [Fact]
    public void Stemmer_GroupsRussianWordForms()
    {
        Assert.Equal("вагон", RussianSnowballStemmer.Stem("вагона"));
        Assert.Equal(
            RussianSnowballStemmer.Stem("клетка"),
            RussianSnowballStemmer.Stem("клетки"));
    }

    [Fact]
    public void Normalize_JoinsHyphenatedLineAndCollapsesSpaces()
    {
        var text = DocumentTextParser.Normalize("вагон-\nы   стоят\n\n\nздесь");

        Assert.Equal("вагоны стоят\n\nздесь", text);
    }

    [Fact]
    public async Task EmptyFile_DoesNotProduceCards()
    {
        var result = await _import.PrepareAsync(new MemoryStream(), "конспект.txt");

        Assert.False(result.IsValid);
        Assert.Equal(DocumentTextParser.EmptyFileMessage, result.Error);
        Assert.Empty(result.Drafts);
    }

    [Fact]
    public async Task BlankText_DoesNotProduceCards()
    {
        var result = await _import.PrepareAsync(Text("   \n\t  "), "конспект.txt");

        Assert.False(result.IsValid);
        Assert.Equal(DocumentTextParser.NoTextMessage, result.Error);
    }

    [Fact]
    public async Task PdfWithTextLayer_ExtractsText()
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        page.AddText("Mitosis splits one cell.", 12, new PdfPoint(25, 700), font);
        var parsed = await _parser.ParseAsync(new MemoryStream(builder.Build()), "notes.pdf");

        Assert.True(parsed.IsValid);
        Assert.Contains("Mitosis", parsed.Text);
    }

    [Fact]
    public async Task ScannedPdf_DoesNotProduceCards()
    {
        var result = await _import.PrepareAsync(new MemoryStream("%PDF-1.4\nnot-a-document"u8.ToArray()), "scan.pdf");

        Assert.False(result.IsValid);
        Assert.Equal(DocumentTextParser.NoTextMessage, result.Error);
        Assert.Empty(result.Drafts);
    }

    [Fact]
    public async Task TxtNotes_ProduceClozeDraftsWithoutSaving()
    {
        const string notes = """
            Митоз — это деление клетки.
            В результате митоза образуются две дочерние клетки.
            """;

        var result = await _import.PrepareAsync(Text(notes), "биология.txt");

        Assert.True(result.IsValid, OnnxTermRanker.LastError);
        Assert.True(result.ModelUsed, OnnxTermRanker.LastError);
        Assert.Contains("Варианты:", result.Drafts[0].Question);
        Assert.NotEmpty(result.Drafts);
        Assert.All(result.Drafts, draft =>
        {
            Assert.Contains("_____", draft.Question);
            Assert.DoesNotContain("_____", draft.Answer);
            Assert.True(draft.Answer.Length >= 4);
            Assert.Contains(draft.Answer, notes, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task WordsOnlyImport_DoesNotRunTheModel()
    {
        const string notes = "Митоз — это деление клетки. В результате митоза образуются две дочерние клетки.";

        var result = await _import.PrepareAsync(Text(notes), "биология.txt", useLocalModel: false);

        Assert.True(result.IsValid);
        Assert.False(result.ModelUsed);
        Assert.Contains("_____", result.Drafts[0].Question);
    }

    [Fact]
    public void Choices_DifferBetweenCardsAndKeepTheAnswer()
    {
        const string notes = """
            Бактерии живут в почве и воде.
            Возраст дерева считают по кольцам.
            Голосеменные растения не образуют плод.
            Клетка содержит ядро и цитоплазму.
            Митоз делит ядро материнской клетки.
            Фотосинтез идет в зеленых хлоропластах.
            """;

        var generator = new ClozeQuestionGenerator();
        var first = generator.Generate(notes, useLocalModel: false);
        var second = generator.Generate(notes, useLocalModel: false);

        Assert.True(first.Count >= 4);
        var distractors = first
            .Select(card => ChoiceText.Split(card.Question).Options
                .Where(option => !option.Equals(card.Answer, StringComparison.OrdinalIgnoreCase))
                .OrderBy(option => option, StringComparer.Ordinal)
                .ToArray())
            .ToList();
        Assert.Contains(distractors, set => !set.SequenceEqual(distractors[0]));
        Assert.All(first, card => Assert.Contains(
            card.Answer,
            ChoiceText.Split(card.Question).Options,
            StringComparer.OrdinalIgnoreCase));
        Assert.Equal(
            first.Select(card => card.Question),
            second.Select(card => card.Question));
    }

    [Fact]
    public void ChoiceText_SplitsOptionsFromTheQuestion()
    {
        var split = ChoiceText.Split("Митоз — это _____.\nВарианты: деление; клетка; митоз; орган");

        Assert.Equal("Митоз — это _____.", split.Prompt);
        Assert.Equal(["деление", "клетка", "митоз", "орган"], split.Options);
        Assert.Equal("Обычный вопрос", ChoiceText.Split("Обычный вопрос").Prompt);
        Assert.Empty(ChoiceText.Split("Обычный вопрос").Options);
    }

    [Fact]
    public async Task Windows1251Text_IsRead()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding(1251).GetBytes("Митоз это деление клетки на две части.");

        var parsed = await _parser.ParseAsync(new MemoryStream(bytes), "конспект.txt");

        Assert.True(parsed.IsValid);
        Assert.Contains("Митоз", parsed.Text);
    }

    [Fact]
    public void DueTodayLabel_ReflectsCount()
    {
        Assert.Equal("К повторению сегодня: нет", ReviewSession.FormatDueToday(0));
        Assert.Equal("К повторению сегодня: 3", ReviewSession.FormatDueToday(3));
        Assert.Equal("Уже в очереди на сегодня", ReviewSession.DescribeAppearance(new DateTime(2026, 12, 9), new DateTime(2026, 12, 9)));
        Assert.Equal("Появится завтра", ReviewSession.DescribeAppearance(new DateTime(2026, 12, 10), new DateTime(2026, 12, 9)));
        Assert.Equal("Появится через 5 дн.", ReviewSession.DescribeAppearance(new DateTime(2026, 12, 14), new DateTime(2026, 12, 9)));
    }

    private static MemoryStream Text(string value) => new(Encoding.UTF8.GetBytes(value));
}
