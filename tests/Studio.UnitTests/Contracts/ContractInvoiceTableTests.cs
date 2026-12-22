using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using Studio.Application.Features.Contracts;
using Studio.Domain.Entities.Contracts;
using Studio.Infrastructure.Services.Contracts;
using Xunit;

namespace Studio.UnitTests.Contracts;

public class ContractInvoiceTableTests
{
    private readonly OpenXmlContractEngine _engine = new();

    private static Paragraph P(string text) => new(new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve }));

    private static Table T(params string[][] rows)
    {
        var table = new Table(
            new TableProperties(new BiDiVisual(), new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" }),
            new TableGrid(rows[0].Select(_ => new GridColumn { Width = "1500" })));
        foreach (var row in rows)
            table.Append(new TableRow(row.Select(c => new TableCell(
                new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = "1500" }), P(c)))));
        return table;
    }

    private static byte[] Doc(params OpenXmlElement[] blocks)
    {
        using var ms = new MemoryStream();
        using (var d = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var main = d.AddMainDocumentPart();
            main.Document = new Document(new Body(blocks));
            main.Document.Body.Append(new SectionProperties());
        }
        return ms.ToArray();
    }

    private static readonly string[] Header = ["ردیف", "شرح خدمات", "مقدار", "فی", "جمع کل"];
    private static Table ServiceTable() => T(Header, ["۱", "", "", "", ""], ["۲", "", "", "", ""], ["۳", "", "", "", ""]);

    private static ContractProjectData Data(params ContractInvoiceData[] invoices)
    {
        var data = new ContractProjectData { IsToman = true };
        data.Invoices.AddRange(invoices);
        return data;
    }

    private static ContractInvoiceData Invoice(int number, decimal discount, decimal tax, params string[] titles) => new()
    {
        Number = number, Date = "1405/09/24", Sum = 1000 * titles.Length, Discount = discount, Tax = tax,
        Lines = titles.Select(t => new ContractInvoiceLine { Title = t, Count = 1, UnitPrice = 1000, Total = 1000 }).ToList()
    };

    private static ContractTemplateField Mapping(bool totals = true)
    {
        var columns = Header.Select((h, i) => new ContractColumnMapping { Index = i, Header = h, Column = ContractInvoiceTables.GuessColumn(h) }).ToList();
        return new ContractTemplateField
        {
            SlotId = "table:0", Mode = "invoices", ShowTotals = totals,
            ColumnsJson = System.Text.Json.JsonSerializer.Serialize(columns, ContractJson.Options)
        };
    }

    private T2 Read<T2>(byte[] docx, Func<Body, T2> read)
    {
        using var ms = new MemoryStream(docx);
        using var d = WordprocessingDocument.Open(ms, false);
        Assert.Empty(new OpenXmlValidator().Validate(d).Select(e => e.Description));
        return read(d.MainDocumentPart.Document.Body);
    }

    private static string TextOf(OpenXmlElement e) => string.Concat(e.Descendants<Text>().Select(t => t.Text));
    private static List<string[]> Rows(Table t) => t.Elements<TableRow>().Select(r => r.Elements<TableCell>().Select(c => TextOf(c)).ToArray()).ToList();

    private byte[] Render(byte[] docx, ContractProjectData data, string placement, params ContractTemplateField[] fields)
        => _engine.Render(docx, ContractRenderer.Build(data, fields, new Dictionary<string, string>(), placement));

    [Fact]
    public void Analyze_returns_service_table_slot_without_changing_other_slot_ids()
    {
        var alone = _engine.Analyze(Doc(P("آقای ........"), P("تلفن ........"))).Data.Slots.Select(s => s.SlotId).ToArray();
        var r = _engine.Analyze(Doc(P("آقای ........"), T(["نام", "امضا"], ["علی", "رضا"]), ServiceTable(), P("تلفن ........"))).Data;

        var table = Assert.Single(r.Slots, s => s.Kind == "table");
        Assert.Equal("table:1", table.SlotId);
        Assert.Equal("invoices", table.SuggestedKey);
        Assert.Equal(["rowNo", "title", "count", "unitPrice", "total"], table.Columns.Select(c => c.SuggestedColumn));
        Assert.Equal("table:1", r.Blocks.Where(b => b.Type == "table").ElementAt(1).TableSlotId);
        Assert.Null(r.Blocks.First(b => b.Type == "table").TableSlotId);
        Assert.Equal(alone, r.Slots.Where(s => s.Kind != "table").Select(s => s.SlotId));
    }

    [Fact]
    public void Render_prints_one_table_per_invoice_with_heading_lines_and_totals()
    {
        var docx = Doc(P("متن"), ServiceTable(), P("پایان"));
        var result = Render(docx, Data(Invoice(7, 0, 0, "عکاسی", "فیلمبرداری"), Invoice(9, 100, 90, "آلبوم")), "table", Mapping());

        Read(result, body =>
        {
            var tables = body.Elements<Table>().ToList();
            Assert.Equal(2, tables.Count);
            var first = Rows(tables[0]);
            Assert.Equal(Header, first[0]);
            Assert.Equal(["۱", "عکاسی", "۱", "۱٬۰۰۰", "۱٬۰۰۰"], first[1]);
            Assert.Equal("فیلمبرداری", first[2][1]);
            Assert.Equal(["جمع کل", "۲٬۰۰۰"], first[3]);
            Assert.Equal(["مبلغ قابل پرداخت", "۲٬۰۰۰"], first[4]);
            Assert.Equal(5, first.Count);
            Assert.Equal(["جمع کل", "تخفیف", "مالیات", "مبلغ قابل پرداخت"], Rows(tables[1]).Skip(2).Select(x => x[0]));
            Assert.Equal("۹۹۰", Rows(tables[1])[5][1]);
            var text = body.Elements<Paragraph>().Select(TextOf).ToList();
            Assert.Contains("فاکتور شماره ۷ – تاریخ ۱۴۰۵/۰۹/۲۴", text);
            Assert.Contains("فاکتور شماره ۹ – تاریخ ۱۴۰۵/۰۹/۲۴", text);
            return true;
        });
    }

    [Fact]
    public void Render_keeps_footer_rows_and_replaces_an_items_loop_row()
    {
        var table = T(Header, ["{{#اقلام}}", "{{عنوان}}", "", "", "{{/اقلام}}"], ["", "امضای مشتری", "", "", ""]);
        var result = Render(Doc(table), Data(Invoice(1, 0, 0, "{{نام_داماد}}")), "table", Mapping(totals: false));

        Read(result, body =>
        {
            var rows = Rows(body.Elements<Table>().Single());
            Assert.Equal(3, rows.Count);
            Assert.Equal("{{نام_داماد}}", rows[1][1]); // متن فاکتور برچسب نیست
            Assert.Equal("امضای مشتری", rows[2][1]);
            return true;
        });
    }

    [Theory]
    [InlineData("table")]
    [InlineData("end")]
    public void Render_without_invoices_leaves_the_template_as_it_is(string placement)
    {
        var result = Render(Doc(ServiceTable()), Data(), placement, Mapping());
        Read(result, body =>
        {
            Assert.Equal(4, Rows(body.Elements<Table>().Single()).Count);
            Assert.Empty(body.Elements<Paragraph>());
            return true;
        });
    }

    [Theory]
    [InlineData(null)] // قالب‌های قبلی
    [InlineData("end")]
    public void Render_appends_invoices_before_the_signature(string placement)
    {
        var result = Render(Doc(P("بند امضا الکترونیک"), P("متن"), T(["امضا آتلیه", "امضا مشتری"])), Data(Invoice(3, 0, 0, "عکاسی")), placement);

        Read(result, body =>
        {
            var blocks = body.ChildElements.Select(e => e is Table ? "[table] " + TextOf(e) : TextOf(e)).ToList();
            var heading = blocks.FindIndex(b => b.StartsWith("فاکتور شماره ۳"));
            var invoice = blocks.FindIndex(b => b.StartsWith("[table] ردیف"));
            var signature = blocks.FindIndex(b => b.StartsWith("[table] امضا"));
            Assert.True(heading > 1 && invoice == heading + 1 && signature > invoice + 1, string.Join(" / ", blocks));
            Assert.IsType<SectionProperties>(body.LastChild);
            return true;
        });
    }

    [Fact]
    public void Render_appends_at_the_end_without_a_signature_and_prints_nothing_for_none()
    {
        var data = Data(Invoice(3, 0, 0, "عکاسی"));
        Read(Render(Doc(P("متن")), data, "end"), body =>
        {
            Assert.Single(body.Elements<Table>());
            Assert.IsType<SectionProperties>(body.LastChild);
            return true;
        });
        Read(Render(Doc(P("متن")), data, "none"), body =>
        {
            Assert.Empty(body.Elements<Table>());
            return true;
        });
    }

    [Theory]
    [InlineData("ردیف", "rowNo")]
    [InlineData("شرح خدمات", "title")]
    [InlineData("تعداد", "count")]
    [InlineData("في", "unitPrice")]
    [InlineData("تخفیف", "discount")]
    [InlineData("مبلغ کل", "total")]
    [InlineData("توضیحات", "description")]
    [InlineData("امضا", null)]
    public void GuessColumn_matches_the_editor(string header, string expected)
        => Assert.Equal(expected, ContractInvoiceTables.GuessColumn(header));
}
