using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Studio.Application.Features.Contracts;
using Studio.Infrastructure.Services.Contracts;

namespace Studio.UnitTests.Contracts;

public class ContractWordOutputTests
{
    [Theory]
    [InlineData("1405-12", "C-9", "خانواده رضایی", "1405/09/26", "قرارداد_1405-12_خانواده_رضایی_1405-09-26.docx")]
    [InlineData("  ", "5511", "علی‌زاده", "1405/09/26", "قرارداد_5511_علی‌زاده_1405-09-26.docx")]
    [InlineData("12/3:4*?", "5511", "a<b>|\"c\\d‮..", "1405/09/26", "قرارداد_12_3_4_a_b_c_d_1405-09-26.docx")]
    [InlineData(null, null, null, null, "قرارداد.docx")]
    public void File_name_is_meaningful_and_safe_for_windows(string number, string code, string customer, string date, string expected)
        => Assert.Equal(expected, ContractFileName.Build(number, code, customer, date));

    [Fact]
    public void Long_values_stay_within_the_stored_column()
        => Assert.True(ContractFileName.Build(new string('1', 500), "c", new string('ا', 500), "1405/09/26").Length <= 120);

    [Fact]
    public void An_inserted_date_is_not_reversed_by_word()
    {
        using var ms = new MemoryStream();
        using (var d = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
            d.AddMainDocumentPart().Document = new Document(new Body(new Paragraph(new Run(
                new RunProperties(new RightToLeftText()), new Text("تاریخ {{تاریخ}} است")))));

        var result = new OpenXmlContractEngine().Render(ms.ToArray(), new ContractRenderContext
        {
            Scalar = (_, _) => "۱۴۰۵/۰۹/۲۶", Invoices = [], InvoiceTables = [], Rows = _ => []
        });

        using var output = new MemoryStream(result);
        using var doc = WordprocessingDocument.Open(output, false);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(doc));
        var runs = doc.MainDocumentPart!.Document.Body!.Descendants<Run>().ToList();
        Assert.Equal(["تاریخ ", "۱۴۰۵/۰۹/۲۶", " است"], runs.Select(r => r.InnerText));
        Assert.Null(runs[1].RunProperties!.RightToLeftText);
        Assert.NotNull(runs[1].RunProperties!.ComplexScript);
        Assert.NotNull(runs[2].RunProperties!.RightToLeftText);
    }

    [Theory]
    // A tag Word split across runs (spell check does this to hand-typed tags).
    [InlineData(new[] { "تاریخ {{تا", "ریخ}} است" }, "۱۴۰۵/۰۹/۲۶", new[] { "تاریخ ", "۱۴۰۵/۰۹/۲۶", " است" })]
    // A multi-line value with a date on a middle line stays in order.
    [InlineData(new[] { "{{تاریخ}}." }, "یک\nدو ۱۴۰۵/۰۹/۲۶ دو\nسه", new[] { "یک", "دو ", "۱۴۰۵/۰۹/۲۶", " دو", "سه." })]
    public void Splitting_for_a_date_keeps_the_text_in_order(string[] template, string value, string[] expected)
    {
        using var ms = new MemoryStream();
        using (var d = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
            d.AddMainDocumentPart().Document = new Document(new Body(new Paragraph(
                template.Select(x => new Run(new RunProperties(new RightToLeftText()), new Text(x) { Space = SpaceProcessingModeValues.Preserve })))));

        var result = new OpenXmlContractEngine().Render(ms.ToArray(), new ContractRenderContext
        {
            Scalar = (_, _) => value, Invoices = [], InvoiceTables = [], Rows = _ => []
        });

        using var output = new MemoryStream(result);
        using var doc = WordprocessingDocument.Open(output, false);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(doc));
        Assert.Equal(expected, doc.MainDocumentPart!.Document.Body!.Descendants<Run>().Select(r => r.InnerText).Where(x => x.Length > 0));
    }

    [Fact]
    public void Output_carries_no_edit_protection()
    {
        using var ms = new MemoryStream();
        using (var d = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var main = d.AddMainDocumentPart();
            main.Document = new Document(new Body(
                new SdtBlock(new SdtProperties(new Lock { Val = LockingValues.SdtContentLocked }),
                    new SdtContentBlock(new Paragraph(new Run(new Text("متن")))))));
            main.AddNewPart<DocumentSettingsPart>().Settings = new Settings(
                new WriteProtection { Recommended = true },
                new DocumentProtection { Edit = DocumentProtectionValues.ReadOnly, Enforcement = true });
        }

        var result = new OpenXmlContractEngine().Render(ms.ToArray(), new ContractRenderContext
        {
            Scalar = (_, _) => null, Invoices = [], InvoiceTables = [], Rows = _ => []
        });

        using var output = new MemoryStream(result);
        using var doc = WordprocessingDocument.Open(output, false);
        var settings = doc.MainDocumentPart!.DocumentSettingsPart!.Settings;
        Assert.Empty(settings.Elements<DocumentProtection>());
        Assert.Empty(settings.Elements<WriteProtection>());
        Assert.Empty(doc.MainDocumentPart.Document.Descendants<Lock>());
    }
}
