using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;
using Studio.Application.Features.Contracts;

namespace Studio.Infrastructure.Services.Contracts;

/// <summary>فاکتورهای پروژه در قرارداد: برای هر فاکتور یک جدول واقعی Word (در جای جدول قالب، یا انتهای سند).</summary>
public sealed partial class OpenXmlContractEngine
{
    private static readonly string[] MoneyColumns = ["unitPrice", "discount", "total"];

    /// <summary>ردیف‌های جدول قالب، پیش از پر شدن برچسب‌ها دسته‌بندی می‌شوند.</summary>
    private sealed record TablePlan(Table Table, ContractInvoiceTableTarget Target, TableRow Template, List<TableRow> Removable);

    private static List<TablePlan> PlanInvoiceTables(Body body, ContractRenderContext ctx)
    {
        var plans = new List<TablePlan>();
        if (ctx.Invoices.Count == 0) return plans; // بدون فاکتور جدول قالب دست‌نخورده چاپ می‌شود
        var tables = body.Elements<Table>().ToList();
        foreach (var target in ctx.InvoiceTables)
        {
            if (target.TableIndex < 0 || target.TableIndex >= tables.Count) continue;
            var table = tables[target.TableIndex];
            var rows = table.Elements<TableRow>().ToList();
            if (rows.Count == 0) continue;
            var bodyRows = rows.Skip(1).ToList();
            var template = bodyRows.FirstOrDefault(IsLoopRow) ?? bodyRows.FirstOrDefault() ?? rows[0];
            var removable = bodyRows
                .Where(r => r != template && r.Elements<TableCell>().All(c => ContractInvoiceTables.IsBlankCell(CellText(c))))
                .ToList();
            plans.Add(new TablePlan(table, target, template, removable));
        }
        return plans;
    }

    private static bool IsLoopRow(TableRow row)
        => Find(string.Concat(row.Descendants<Paragraph>().Select(TextOf))).Any(m => m.IsLoop);

    private static string CellText(TableCell cell) => string.Concat(cell.Descendants<Paragraph>().Select(TextOf));

    // ---------------------------------------------------------------- template tables

    private static void ExpandInvoiceTable(TablePlan plan, IReadOnlyList<ContractInvoicePrint> invoices)
    {
        var rows = plan.Table.Elements<TableRow>().ToList();
        var templateAt = rows.IndexOf(plan.Template);
        var removeAt = plan.Removable.Select(r => rows.IndexOf(r)).ToHashSet();
        var style = RunStyleOf(rows[0]);

        for (var n = 0; n < invoices.Count; n++)
        {
            var invoice = invoices[n];
            var copy = (Table)plan.Table.CloneNode(true);
            StripIds(copy);
            var copyRows = copy.Elements<TableRow>().ToList();
            var template = copyRows[templateAt];
            var headerOnly = templateAt == 0;

            var added = new List<TableRow>();
            foreach (var line in invoice.Lines)
            {
                var row = NewRowFrom(template, headerOnly);
                var cells = row.Elements<TableCell>().ToList();
                foreach (var cell in cells) SetCellText(cell, "", style);
                foreach (var column in plan.Target.Columns)
                    if (column.Column != null && column.Index >= 0 && column.Index < cells.Count
                        && line.TryGetValue(column.Column, out var value))
                        SetCellText(cells[column.Index], value, style);
                added.Add(row);
            }
            if (plan.Target.ShowTotals)
                added.AddRange(invoice.Totals.Select(t => TotalRow(template, headerOnly, plan.Target.Columns, t, style)));

            OpenXmlElement anchor = template;
            foreach (var row in added)
            {
                anchor.InsertAfterSelf(row);
                anchor = row;
            }
            if (!headerOnly) template.Remove();
            foreach (var i in removeAt) copyRows[i].Remove();

            if (n > 0) plan.Table.InsertBeforeSelf(new Paragraph());
            plan.Table.InsertBeforeSelf(Heading(invoice.Heading, style));
            plan.Table.InsertBeforeSelf(copy);
        }

        // دو جدول پشت سر هم در Word یکی می‌شوند.
        if (plan.Table.NextSibling() is Table) plan.Table.InsertBeforeSelf(new Paragraph());
        plan.Table.Remove();
    }

    private static TableRow NewRowFrom(TableRow template, bool isHeader)
    {
        var row = (TableRow)template.CloneNode(true);
        if (isHeader) row.TableRowProperties?.RemoveAllChildren<TableHeader>();
        foreach (var cell in row.Elements<TableCell>())
            if (cell.TableCellProperties != null) cell.TableCellProperties.VerticalMerge = null;
        return row;
    }

    /// <summary>عنوان در خانه‌های ادغام‌شده‌ی پیش از ستون مبلغ، مقدار در آخرین ستون پولی نگاشت‌شده.</summary>
    private static TableRow TotalRow(TableRow template, bool isHeader, IReadOnlyList<ContractColumnMapping> columns,
        ContractInvoiceTotal total, RunProperties style)
    {
        var row = NewRowFrom(template, isHeader);
        var cells = row.Elements<TableCell>().ToList();
        if (cells.Count == 0) return row;
        foreach (var cell in cells) SetCellText(cell, "", style);

        var valueAt = columns.Where(c => MoneyColumns.Contains(c.Column) && c.Index >= 0 && c.Index < cells.Count)
            .Select(c => c.Index).DefaultIfEmpty(cells.Count - 1).Max();
        if (cells.Count == 1)
        {
            SetCellText(cells[0], total.Label + ": " + total.Value, style, bold: true);
            return row;
        }
        // مقدار در اولین خانه باشد: عنوان در خانه‌های بعدی ادغام می‌شود.
        var labelCells = valueAt > 0 ? cells.Take(valueAt).ToList() : cells.Skip(1).ToList();
        SetCellText(cells[valueAt], total.Value, style, bold: true);
        Merge(labelCells);
        SetCellText(labelCells[0], total.Label, style, bold: true);
        return row;
    }

    private static void Merge(List<TableCell> cells)
    {
        if (cells.Count < 2) return;
        var span = cells.Sum(c => c.TableCellProperties?.GridSpan?.Val?.Value ?? 1);
        var widths = cells.Select(c => c.TableCellProperties?.TableCellWidth).ToList();
        var first = cells[0].TableCellProperties ??= new TableCellProperties();
        first.GridSpan = new GridSpan { Val = span };
        first.HorizontalMerge = null;
        first.TableCellWidth = widths.All(w => w?.Type?.Value == TableWidthUnitValues.Dxa && int.TryParse(w.Width?.Value, out _))
            ? new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = widths.Sum(w => int.Parse(w.Width.Value)).ToString() }
            : null;
        foreach (var cell in cells.Skip(1)) cell.Remove();
    }

    // ---------------------------------------------------------------- end of document

    /// <summary>جدول ساده‌ی راست‌به‌چپ برای هر فاکتور، پیش از آخرین پاراگراف «امضا» و در غیر این صورت انتهای سند.</summary>
    private static void AppendInvoices(Body body, IReadOnlyList<ContractInvoicePrint> invoices)
    {
        if (invoices.Count == 0) return;
        var style = DocumentFontOf(body);

        OpenXmlElement anchor = body.Descendants<Paragraph>().LastOrDefault(p => TextOf(p).Contains("امضا"));
        while (anchor != null && anchor.Parent != body) anchor = anchor.Parent;
        anchor ??= body.Elements<SectionProperties>().LastOrDefault();

        void Add(OpenXmlElement element)
        {
            if (anchor != null) anchor.InsertBeforeSelf(element);
            else body.Append(element);
        }

        // جدول قبلی سند به جدول فاکتور نچسبد.
        var previous = anchor != null ? anchor.PreviousSibling() : body.LastChild;
        if (previous is Table) Add(new Paragraph());

        for (var n = 0; n < invoices.Count; n++)
        {
            if (n > 0) Add(new Paragraph());
            Add(Heading(invoices[n].Heading, style));
            Add(PlainTable(invoices[n], style));
        }
        Add(new Paragraph());
    }

    private static readonly (string Column, string Header, int Width)[] PlainColumns =
        [("rowNo", "ردیف", 800), ("title", "شرح خدمات", 4000), ("count", "تعداد", 900), ("unitPrice", "فی", 1700), ("total", "جمع", 1700)];

    private static Table PlainTable(ContractInvoicePrint invoice, RunProperties style)
    {
        static T Line<T>() where T : BorderType, new() => new() { Val = BorderValues.Single, Size = 4, Color = "auto" };

        var table = new Table(
            new TableProperties(
                new BiDiVisual(),
                new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" },
                new TableBorders(Line<TopBorder>(), Line<LeftBorder>(), Line<BottomBorder>(), Line<RightBorder>(),
                    Line<InsideHorizontalBorder>(), Line<InsideVerticalBorder>())),
            new TableGrid(PlainColumns.Select(c => new GridColumn { Width = c.Width.ToString() })));

        TableRow Row(IReadOnlyList<string> values, bool bold)
        {
            var row = new TableRow();
            for (var i = 0; i < values.Count; i++)
            {
                var cell = new TableCell(new TableCellProperties
                {
                    TableCellWidth = new TableCellWidth { Type = TableWidthUnitValues.Dxa, Width = PlainColumns[i].Width.ToString() }
                }, new Paragraph(new ParagraphProperties { BiDi = new BiDi() }));
                SetCellText(cell, values[i], style, bold);
                row.Append(cell);
            }
            return row;
        }

        var header = Row(PlainColumns.Select(c => c.Header).ToList(), bold: true);
        header.PrependChild(new TableRowProperties(new TableHeader()));
        table.Append(header);
        foreach (var line in invoice.Lines)
            table.Append(Row(PlainColumns.Select(c => line.GetValueOrDefault(c.Column)).ToList(), bold: false));

        var columns = PlainColumns.Select((c, i) => new ContractColumnMapping { Index = i, Column = c.Column }).ToList();
        var template = Row(PlainColumns.Select(_ => "").ToList(), bold: false);
        foreach (var total in invoice.Totals)
            table.Append(TotalRow(template, false, columns, total, style));
        return table;
    }

    // ---------------------------------------------------------------- text helpers

    private static Paragraph Heading(string text, RunProperties style)
    {
        var run = NewRun(text, style, bold: true);
        var paragraph = new Paragraph(new ParagraphProperties { KeepNext = new KeepNext(), BiDi = new BiDi() }, run);
        KeepDatesInOrder(run, run.Elements<Text>().First(), 0, text.Length);
        return paragraph;
    }

    private static Run NewRun(string text, RunProperties style, bool bold)
    {
        var properties = (RunProperties)style?.CloneNode(true) ?? new RunProperties();
        if (bold)
        {
            properties.Bold = new Bold();
            properties.BoldComplexScript = new BoldComplexScript();
        }
        properties.RightToLeftText = new RightToLeftText();
        var run = new Run(properties);
        var lines = (text ?? "").Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) run.Append(new Break());
            run.Append(new Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve });
        }
        return run;
    }

    /// <summary>متن خانه عوض می‌شود؛ ویژگی‌های خانه، پاراگراف اول و قلم آن حفظ می‌شود.</summary>
    private static void SetCellText(TableCell cell, string text, RunProperties fallback, bool bold = false)
    {
        var paragraph = cell.Elements<Paragraph>().FirstOrDefault() ?? cell.Descendants<Paragraph>().FirstOrDefault();
        var properties = paragraph?.ParagraphProperties;
        var runStyle = paragraph?.Descendants<Run>().FirstOrDefault()?.RunProperties
                       ?? FromMark(properties?.ParagraphMarkRunProperties) ?? fallback;

        var replacement = new Paragraph();
        if (properties != null) replacement.ParagraphProperties = (ParagraphProperties)properties.CloneNode(true);
        if (!string.IsNullOrEmpty(text)) replacement.Append(NewRun(text, runStyle, bold));

        foreach (var child in cell.ChildElements.Where(c => c is not TableCellProperties).ToList()) child.Remove();
        cell.Append(replacement);
    }

    private static RunProperties FromMark(ParagraphMarkRunProperties mark)
    {
        if (mark == null) return null;
        var children = mark.ChildElements.Where(c => c is not (Inserted or Deleted or MoveFrom or MoveTo)).ToList();
        return children.Count == 0 ? null : new RunProperties(children.Select(c => c.CloneNode(true)));
    }

    /// <summary>قلم و اندازه‌ی ردیف عنوان (بدون رنگ و ضخامت) برای خانه‌هایی که خودشان قلم ندارند.</summary>
    private static RunProperties RunStyleOf(OpenXmlElement element) => FontOnly(element.Descendants<Run>().FirstOrDefault()?.RunProperties);

    private static RunProperties DocumentFontOf(Body body)
        => FontOnly(body.Descendants<Run>().Select(r => r.RunProperties).FirstOrDefault(r => r?.RunFonts != null));

    private static RunProperties FontOnly(RunProperties source)
    {
        var result = new RunProperties();
        if (source?.RunFonts != null) result.RunFonts = (RunFonts)source.RunFonts.CloneNode(true);
        if (source?.FontSize != null) result.FontSize = (FontSize)source.FontSize.CloneNode(true);
        if (source?.FontSizeComplexScript != null) result.FontSizeComplexScript = (FontSizeComplexScript)source.FontSizeComplexScript.CloneNode(true);
        return result;
    }

    /// <summary>شناسه‌های یکتا (نشانک، paraId) در کپی جدول تکرار نشوند.</summary>
    private static void StripIds(OpenXmlElement element)
    {
        foreach (var mark in element.Descendants().Where(e => e is BookmarkStart or BookmarkEnd).ToList()) mark.Remove();
        foreach (var p in element.Descendants<Paragraph>()) { p.ParagraphId = null; p.TextId = null; }
        foreach (var r in element.Descendants<TableRow>()) { r.ParagraphId = null; r.TextId = null; }
    }
}
