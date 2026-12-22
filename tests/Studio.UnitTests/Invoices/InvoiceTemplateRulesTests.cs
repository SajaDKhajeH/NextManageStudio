using Studio.Application.Features.Invoices.Templates;

namespace Studio.UnitTests.Invoices;

public class InvoiceTemplateRulesTests
{
    private static InvoiceLayout Layout(InvoiceFieldBox field = null, InvoiceItemsTable table = null) => new()
    {
        Fields = field is null ? [] : [field],
        Table = table
    };

    private static InvoiceFieldBox Field(string key = "invoice.number", double x = .1, double w = .2)
        => new() { Key = key, X = x, Y = .1, W = w, H = .03 };

    private static InvoiceItemsTable Table(int rows = 10, params string[] columns) => new()
    {
        X = .1, Y = .4, W = .8, H = .3, MaxRows = rows,
        Columns = columns.Select(c => new InvoiceTableColumn { Key = c, W = .2 }).ToList()
    };

    [Theory]
    [InlineData("invoice.number", true)]
    [InlineData("studio.logo", true)]
    [InlineData("tag.family.12", true)]
    [InlineData("tag.project.12", false)]
    [InlineData("tag.family.x", false)]
    [InlineData("items", false)]
    [InlineData(null, false)]
    public void Only_catalog_keys_and_family_tags_can_be_placed(string key, bool valid)
        => Assert.Equal(valid, InvoiceTemplateRules.IsValidKey(key));

    [Fact]
    public void A_layout_inside_the_page_is_accepted()
        => Assert.Null(InvoiceTemplateRules.Validate(Layout(Field(), Table(10, "index", "title", "total"))));

    [Theory]
    [InlineData(.9, .2)]
    [InlineData(-.1, .2)]
    [InlineData(double.NaN, .2)]
    [InlineData(.1, 0)]
    public void Boxes_outside_the_page_are_refused(double x, double w)
        => Assert.NotNull(InvoiceTemplateRules.Validate(Layout(Field(x: x, w: w))));

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public void Row_count_is_bounded(int rows)
        => Assert.NotNull(InvoiceTemplateRules.Validate(Layout(table: Table(rows, "title"))));

    [Fact]
    public void Table_columns_must_be_known_and_distinct()
    {
        Assert.NotNull(InvoiceTemplateRules.Validate(Layout(table: Table(5))));
        Assert.NotNull(InvoiceTemplateRules.Validate(Layout(table: Table(5, "title", "title"))));
        Assert.NotNull(InvoiceTemplateRules.Validate(Layout(table: Table(5, "cost"))));
    }

    [Fact]
    public void Image_type_and_size_come_from_the_file_header()
    {
        byte[] png =
        [
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
            0, 0, 0x09, 0xB0, 0, 0, 0x0D, 0xB4
        ];
        Assert.True(InvoiceTemplateRules.TryReadImage(png, out var type, out var w, out var h));
        Assert.Equal(("image/png", 2480, 3508), (type, w, h));

        // SOI, an APP0 segment to skip, then the SOF0 frame header.
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 0, 0, 0xFF, 0xC0, 0, 17, 8, 0x0D, 0xB4, 0x09, 0xB0, 3, 0, 0, 0, 0, 0, 0];
        Assert.True(InvoiceTemplateRules.TryReadImage(jpeg, out type, out w, out h));
        Assert.Equal(("image/jpeg", 2480, 3508), (type, w, h));
    }

    [Fact]
    public void Other_files_are_not_images()
    {
        Assert.False(InvoiceTemplateRules.TryReadImage("GIF89a.........................."u8.ToArray(), out _, out _, out _));
        Assert.False(InvoiceTemplateRules.TryReadImage([0xFF, 0xD8, 0xFF], out _, out _, out _));
        Assert.False(InvoiceTemplateRules.TryReadImage(null, out _, out _, out _));
    }
}
