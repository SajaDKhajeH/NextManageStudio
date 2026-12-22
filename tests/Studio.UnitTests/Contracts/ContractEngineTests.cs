using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Studio.Application.Features.Contracts;
using Studio.Infrastructure.Services.Contracts;
using Xunit;

namespace Studio.UnitTests.Contracts;

public class ContractEngineTests
{
    private static byte[] Doc(params string[][] paragraphsAsRuns)
    {
        using var ms = new MemoryStream();
        using (var d = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var main = d.AddMainDocumentPart();
            main.Document = new Document(new Body());
            foreach (var runs in paragraphsAsRuns)
            {
                var p = new Paragraph();
                foreach (var r in runs) p.Append(new Run(new Text(r) { Space = SpaceProcessingModeValues.Preserve }));
                main.Document.Body.Append(p);
            }
        }
        return ms.ToArray();
    }

    private static string AllText(byte[] docx)
    {
        using var ms = new MemoryStream(docx);
        using var d = WordprocessingDocument.Open(ms, false);
        return string.Join("\n", d.MainDocumentPart.Document.Body.Descendants<Paragraph>().Select(p => string.Concat(p.Descendants<Text>().Select(t => t.Text))));
    }

    private readonly OpenXmlContractEngine _engine = new();

    [Fact]
    public void Analyze_finds_dotted_blanks_and_tags_split_across_runs_and_suggests_fields()
    {
        var docx = Doc(
            ["آقای ........................"],
            ["تلفن همراه: ", "............"],
            ["خانم ..........."],
            ["تلفن همراه ............"],
            ["مبلغ: {{مبلغ", "_کل:حروف}}"]);
        var r = _engine.Analyze(docx);
        Assert.True(r.Success, r.Message);
        var keys = r.Data.Slots.Select(s => s.SuggestedKey).ToArray();
        Assert.Equal(["groom.fullName", "groom.mobile", "bride.fullName", "bride.mobile", "invoice.payable"], keys);
        Assert.Equal("words", r.Data.Slots[4].Format);
        Assert.True(r.Data.Slots[0].Confidence >= 0.8);
        Assert.True(r.Data.Slots[1].Confidence < 0.8); // person known only from context → yellow
    }

    [Fact]
    public void Slot_ids_are_stable_between_analyses()
    {
        var docx = Doc(["نام ......."], ["نام ......."]);
        var a = _engine.Analyze(docx).Data.Slots.Select(s => s.SlotId).ToArray();
        var b = _engine.Analyze(docx).Data.Slots.Select(s => s.SlotId).ToArray();
        Assert.Equal(a, b);
        Assert.NotEqual(a[0], a[1]);
    }

    [Fact]
    public void BuildTagged_then_Render_fills_values_and_keeps_blank_for_empty()
    {
        var docx = Doc(["آقای ........"], ["تلفن همراه ..........."]);
        var slots = _engine.Analyze(docx).Data.Slots;
        var tagged = _engine.BuildTagged(docx, new Dictionary<string, string>
        {
            [slots[0].SlotId] = "{{نام_داماد}}", [slots[1].SlotId] = "{{موبایل_داماد}}"
        });
        Assert.Contains("{{نام_داماد}}", AllText(tagged));

        var ctx = new ContractRenderContext
        {
            Scalar = (n, a) => n == "نام_داماد" ? "علی رضایی" : null,
            Rows = _ => []
        };
        var text = AllText(_engine.Render(tagged, ctx));
        Assert.Contains("آقای علی رضایی", text);
        Assert.Contains("تلفن همراه ..........", text);
    }

    [Fact]
    public void Analyze_rejects_non_docx_and_oversized_files()
    {
        Assert.False(_engine.Analyze([1, 2, 3]).Success);
        Assert.False(_engine.Analyze(new byte[OpenXmlContractEngine.MaxBytes + 1]).Success);
    }

    [Fact]
    public void Formatter_writes_money_words_and_dates()
    {
        Assert.Equal("دوازده میلیون و پانصد هزار تومان", ContractFormatter.Money(12_500_000, "words", true));
        Assert.Equal("۱۲٬۵۰۰٬۰۰۰", ContractFormatter.Money(12_500_000, "", true));
        Assert.Equal("۱۲۵٬۰۰۰٬۰۰۰ ریال", ContractFormatter.Money(12_500_000, "rial", true));
        Assert.Equal("هزار", ContractFormatter.NumberToWords(1000));
        Assert.Equal("۲۴ آذر ۱۴۰۵", ContractFormatter.Date("1405/09/24", "long"));
        Assert.Equal("۱۴۰۵/۰۹/۲۴", ContractFormatter.Date("1405/09/24", ""));
    }
}
