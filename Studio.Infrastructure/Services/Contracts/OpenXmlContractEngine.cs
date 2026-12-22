using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Studio.Application.Common;
using Studio.Application.Features.Contracts;

namespace Studio.Infrastructure.Services.Contracts;

/// <summary>
/// پردازش قالب Word با OpenXml. متن هر پاراگراف قبل از تطبیق یکپارچه می‌شود (Word یک برچسب را بین چند run پخش می‌کند)،
/// در Analyze، BuildTagged و Render با همان الگوریتم. قالب‌بندی run اول جای خالی حفظ می‌شود.
/// </summary>
public sealed partial class OpenXmlContractEngine : IContractDocumentEngine
{
    public const int MaxBytes = 5 * 1024 * 1024;
    private const long MaxUncompressedBytes = 60L * 1024 * 1024;
    private const string Blank = "..........";

    private static readonly Regex SlotRegex = new(@"\{\{\s*(?<tag>[^{}]+?)\s*\}\}|(?<dots>[.…_]{4,})", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly char[] LabelTrim = [':', '：', '،', ',', '-', '–', '(', ')', '«', '»', ';', '؛'];

    // ---------------------------------------------------------------- validation

    private static Result Validate(byte[] docx)
    {
        if (docx is null || docx.Length == 0) return Result.Invalid("فایل خالی است");
        if (docx.Length > MaxBytes) return Result.Invalid("حجم فایل بیشتر از ۵ مگابایت است");
        try
        {
            using var ms = new MemoryStream(docx);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
            long total = 0;
            var hasDocument = false;
            foreach (var e in zip.Entries)
            {
                total += e.Length;
                if (total > MaxUncompressedBytes) return Result.Invalid("محتوای فایل بیش از حد بزرگ است");
                if (e.FullName.Equals("word/document.xml", StringComparison.OrdinalIgnoreCase)) hasDocument = true;
                if (e.FullName.Contains("vbaProject", StringComparison.OrdinalIgnoreCase))
                    return Result.Invalid("فایل دارای ماکرو است و پذیرفته نمی‌شود");
            }
            if (!hasDocument) return Result.Invalid("این فایل یک سند Word (docx) معتبر نیست");
            ms.Position = 0;
            using var doc = WordprocessingDocument.Open(ms, false);
            if (doc.DocumentType != WordprocessingDocumentType.Document || doc.MainDocumentPart?.Document?.Body is null)
                return Result.Invalid("فایل فقط باید Word معمولی (docx بدون ماکرو) باشد");
            return Result.Ok();
        }
        catch (Exception ex) when (ex is InvalidDataException or OpenXmlPackageException or System.Xml.XmlException)
        {
            return Result.Invalid("این فایل یک سند Word (docx) معتبر نیست");
        }
    }


    // ---------------------------------------------------------------- traversal

    private static IEnumerable<Paragraph> Paragraphs(OpenXmlElement container)
    {
        foreach (var child in container.ChildElements)
        {
            switch (child)
            {
                case Paragraph p: yield return p; break;
                case Table t:
                    foreach (var row in t.Elements<TableRow>())
                        foreach (var cell in row.Elements<TableCell>())
                            foreach (var p in Paragraphs(cell)) yield return p;
                    break;
                case SdtBlock sdt when sdt.SdtContentBlock != null:
                    foreach (var p in Paragraphs(sdt.SdtContentBlock)) yield return p;
                    break;
            }
        }
    }

    private static List<Text> TextsOf(Paragraph p)
        => p.Descendants<Text>().Where(t => ReferenceEquals(t.Ancestors<Paragraph>().First(), p)).ToList();

    private static string TextOf(Paragraph p) => string.Concat(TextsOf(p).Select(t => t.Text));

    private sealed class Match1
    {
        public int Start, Length;
        public string Original;
        public bool IsTag;
        public string TagBody;
        public bool IsLoop => IsTag && TagBody.Length > 0 && (TagBody[0] == '#' || TagBody[0] == '/');
    }

    private static List<Match1> Find(string text)
        => SlotRegex.Matches(text).Select(m => new Match1
        {
            Start = m.Index, Length = m.Length, Original = m.Value,
            IsTag = m.Groups["tag"].Success, TagBody = m.Groups["tag"].Success ? m.Groups["tag"].Value.Trim() : null
        }).ToList();

    private sealed class Pass
    {
        private readonly Dictionary<string, int> _seen = new();
        public readonly StringBuilder History = new();
        public string NextId(string kind, string label, string original)
        {
            var k = $"{kind}|{label}|{original}";
            _seen[k] = _seen.TryGetValue(k, out var n) ? n + 1 : 1;
            var hash = SHA1.HashData(Encoding.UTF8.GetBytes(k + "|" + _seen[k]));
            return "s" + Convert.ToHexString(hash)[..10].ToLowerInvariant();
        }
    }

    /// <summary>Scans one paragraph; returns the slots with ids in document order (loop tags are not slots).</summary>
    private static List<(Match1 Match, ContractSlot Slot)> ScanSlots(Paragraph p, Pass pass, out string text)
    {
        text = TextOf(p);
        var result = new List<(Match1, ContractSlot)>();
        var matches = Find(text);
        var prevEnd = 0;
        foreach (var m in matches)
        {
            if (m.IsLoop) { prevEnd = m.Start + m.Length; continue; }
            var slot = new ContractSlot { Kind = m.IsTag ? "tag" : "dots", Original = m.Original };
            if (m.IsTag)
            {
                var colon = m.TagBody.IndexOf(':');
                slot.TagName = (colon < 0 ? m.TagBody : m.TagBody[..colon]).Trim();
                slot.TagArg = colon < 0 ? null : m.TagBody[(colon + 1)..].Trim();
                slot.Label = slot.TagName.Replace('_', ' ');
            }
            else
            {
                var seg = text[prevEnd..m.Start].Trim().Trim(LabelTrim).Trim();
                var words = seg.Split([' ', '\t', ' '], StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim(LabelTrim)).Where(w => w.Length > 0).ToArray();
                slot.Label = string.Join(' ', words.Skip(Math.Max(0, words.Length - 4)));
            }
            var before = pass.History.ToString() + text[..m.Start];
            slot.TextBefore = before.Length > 300 ? before[^300..] : before;
            var ctxStart = Math.Max(0, m.Start - 30);
            var ctxEnd = Math.Min(text.Length, m.Start + m.Length + 30);
            slot.Context = (text[ctxStart..m.Start] + "…" + text[(m.Start + m.Length)..ctxEnd]).Trim();
            slot.SlotId = pass.NextId(slot.Kind, m.IsTag ? slot.TagName : slot.Label, m.IsTag ? slot.TagName : m.Original);
            result.Add((m, slot));
            prevEnd = m.Start + m.Length;
        }
        pass.History.Append(text).Append('\n');
        return result;
    }

    // ---------------------------------------------------------------- Analyze

    public Result<ContractAnalysisResult> Analyze(byte[] docx)
    {
        var v = Validate(docx);
        if (!v.Success) return Result<ContractAnalysisResult>.Invalid(v.Message);
        try
        {
            using var ms = new MemoryStream(docx);
            using var doc = WordprocessingDocument.Open(ms, false);
            var body = doc.MainDocumentPart.Document.Body;
            var pass = new Pass();
            var res = new ContractAnalysisResult();

            List<ContractPart> PartsOf(Paragraph p)
            {
                var scanned = ScanSlots(p, pass, out var text);
                var parts = new List<ContractPart>();
                var pos = 0;
                var byStart = scanned.ToDictionary(x => x.Match.Start);
                foreach (var m in Find(text))
                {
                    if (m.Start > pos) parts.Add(new ContractPart { Text = text[pos..m.Start] });
                    if (byStart.TryGetValue(m.Start, out var s))
                    {
                        parts.Add(new ContractPart { SlotId = s.Slot.SlotId });
                        res.Slots.Add(s.Slot);
                    }
                    pos = m.Start + m.Length;
                }
                if (pos < text.Length) parts.Add(new ContractPart { Text = text[pos..] });
                return parts;
            }

            var tableIndex = -1;
            foreach (var child in body.ChildElements)
            {
                if (child is Paragraph p)
                {
                    var parts = PartsOf(p);
                    if (parts.Count > 0) res.Blocks.Add(new ContractBlock { Type = "p", Parts = parts });
                }
                else if (child is Table t)
                {
                    tableIndex++;
                    var slotsBefore = res.Slots.Count;
                    var rows = new List<List<ContractCell>>();
                    foreach (var row in t.Elements<TableRow>())
                    {
                        var cells = new List<ContractCell>();
                        foreach (var cell in row.Elements<TableCell>())
                        {
                            var c = new ContractCell();
                            foreach (var cp in Paragraphs(cell))
                            {
                                var parts = PartsOf(cp);
                                if (parts.Count == 0) continue;
                                if (c.Parts.Count > 0) c.Parts.Add(new ContractPart { Text = "\n" });
                                c.Parts.AddRange(parts);
                            }
                            cells.Add(c);
                        }
                        rows.Add(cells);
                    }
                    var block = new ContractBlock { Type = "table", Rows = rows };
                    // شناسه‌ی جدول از Pass گرفته نمی‌شود تا شناسه‌ی جاهای خالی قالب‌های قبلی عوض نشود.
                    if (ContractInvoiceTables.Detect(tableIndex, rows) is { } tableSlot)
                    {
                        block.TableSlotId = tableSlot.SlotId;
                        res.Slots.Insert(slotsBefore, tableSlot);
                    }
                    res.Blocks.Add(block);
                }
                else if (child is SdtBlock sdt && sdt.SdtContentBlock != null)
                {
                    foreach (var sp in Paragraphs(sdt.SdtContentBlock))
                    {
                        var parts = PartsOf(sp);
                        if (parts.Count > 0) res.Blocks.Add(new ContractBlock { Type = "p", Parts = parts });
                    }
                }
            }
            foreach (var s in res.Slots.Where(s => s.Kind != ContractInvoiceTables.Kind)) ContractSlotSuggester.Suggest(s);
            return Result<ContractAnalysisResult>.Ok(res);
        }
        catch (Exception ex) when (ex is OpenXmlPackageException or InvalidDataException or System.Xml.XmlException)
        {
            return Result<ContractAnalysisResult>.Invalid("این فایل یک سند Word (docx) معتبر نیست");
        }
    }

    // ---------------------------------------------------------------- text replacement

    private static void ReplaceRange(Paragraph p, int start, int len, string replacement)
    {
        var end = start + len;
        var pos = 0;
        var first = true;
        // Runs are split only after the walk: splitting adds text nodes, and the offsets below count the original ones.
        var inserted = new List<(Run Run, Text Text, int From, int Length)>();
        foreach (var t in TextsOf(p).ToList())
        {
            var s = t.Text ?? "";
            var tStart = pos; pos += s.Length;
            var a = Math.Max(start, tStart); var b = Math.Min(end, pos);
            if (a >= b) continue;
            var head = s[..(a - tStart)];
            var tail = s[(b - tStart)..];
            if (first)
            {
                first = false;
                var lines = replacement.Replace("\r\n", "\n").Split('\n');
                t.Text = head + lines[0] + (lines.Length == 1 ? tail : "");
                t.Space = SpaceProcessingModeValues.Preserve;
                if (lines.Length > 1 && t.Parent is Run run)
                {
                    OpenXmlElement anchor = run;
                    for (var i = 1; i < lines.Length; i++)
                    {
                        var nr = new Run();
                        if (run.RunProperties != null) nr.Append(run.RunProperties.CloneNode(true));
                        nr.Append(new Break());
                        nr.Append(new Text(i == lines.Length - 1 ? lines[i] + tail : lines[i]) { Space = SpaceProcessingModeValues.Preserve });
                        anchor.InsertAfterSelf(nr);
                        anchor = nr;
                        inserted.Add((nr, nr.Elements<Text>().First(), 0, lines[i].Length));
                    }
                }
                if (t.Parent is Run owner) inserted.Add((owner, t, head.Length, lines[0].Length));
            }
            else
            {
                t.Text = head + tail;
                t.Space = SpaceProcessingModeValues.Preserve;
            }
        }
        foreach (var x in inserted) KeepDatesInOrder(x.Run, x.Text, x.From, x.Length);
    }

    [GeneratedRegex(@"\d{4}/\d{1,2}/\d{1,2}")]
    private static partial Regex DatePattern();

    /// <summary>
    /// Word shows a date day-first inside a right-to-left run. An inserted date gets a run of its own that keeps the
    /// complex-script font (<c>w:cs</c>) but not <c>w:rtl</c>. Text typed in the template is never touched.
    /// </summary>
    private static void KeepDatesInOrder(Run run, Text text, int from, int length)
    {
        if (run.RunProperties?.RightToLeftText is null) return;
        var matches = DatePattern().Matches(text.Text).Where(m => m.Index >= from && m.Index + m.Length <= from + length);
        foreach (var m in matches.Reverse())
        {
            var value = text.Text;
            var rest = new Run();
            rest.RunProperties = (RunProperties)run.RunProperties.CloneNode(true);
            var tail = value[(m.Index + m.Length)..];
            if (tail.Length > 0) rest.Append(new Text(tail) { Space = SpaceProcessingModeValues.Preserve });
            foreach (var sibling in text.ElementsAfter().ToList())
            {
                sibling.Remove();
                rest.Append(sibling);
            }

            var date = new Run();
            date.RunProperties = (RunProperties)run.RunProperties.CloneNode(true);
            date.RunProperties.RightToLeftText = null;
            date.RunProperties.ComplexScript = new ComplexScript();
            date.Append(new Text(m.Value));

            text.Text = value[..m.Index];
            text.Space = SpaceProcessingModeValues.Preserve;
            run.InsertAfterSelf(date);
            if (rest.ChildElements.Count > 1) date.InsertAfterSelf(rest);
        }
    }

    // ---------------------------------------------------------------- BuildTagged

    public byte[] BuildTagged(byte[] docx, IReadOnlyDictionary<string, string> replacements)
    {
        using var ms = new MemoryStream();
        ms.Write(docx);
        ms.Position = 0;
        using (var doc = WordprocessingDocument.Open(ms, true))
        {
            var body = doc.MainDocumentPart.Document.Body;
            var pass = new Pass();
            foreach (var p in Paragraphs(body).ToList())
            {
                var scanned = ScanSlots(p, pass, out _);
                foreach (var (m, slot) in Enumerable.Reverse(scanned))
                    if (replacements.TryGetValue(slot.SlotId, out var repl) && repl != null)
                        ReplaceRange(p, m.Start, m.Length, repl);
            }
            doc.MainDocumentPart.Document.Save();
        }
        return ms.ToArray();
    }

    // ---------------------------------------------------------------- Render

    public byte[] Render(byte[] tagged, ContractRenderContext ctx)
    {
        using var ms = new MemoryStream();
        ms.Write(tagged);
        ms.Position = 0;
        using (var doc = WordprocessingDocument.Open(ms, true))
        {
            var main = doc.MainDocumentPart;
            var roots = new List<OpenXmlElement> { main.Document.Body };
            roots.AddRange(main.HeaderParts.Select(h => (OpenXmlElement)h.Header));
            roots.AddRange(main.FooterParts.Select(f => (OpenXmlElement)f.Footer));
            var plans = PlanInvoiceTables(main.Document.Body, ctx);
            var invoiceTables = plans.Select(x => x.Table).ToHashSet();
            foreach (var root in roots)
            {
                ExpandLoops(root, ctx, invoiceTables);
                foreach (var p in root.Descendants<Paragraph>().ToList())
                    FillParagraph(p, ctx.Scalar);
            }
            // پس از پر شدن برچسب‌ها، تا متن اقلام فاکتور هرگز برچسب تلقی نشود.
            foreach (var plan in plans) ExpandInvoiceTable(plan, ctx.Invoices);
            if (ctx.AppendInvoicesAtEnd) AppendInvoices(main.Document.Body, ctx.Invoices);
            AllowEditing(doc, roots);
            main.Document.Save();
        }
        return ms.ToArray();
    }

    /// <summary>The contract is edited before signing: a template's read-only / «final» / locked-control flags are not carried over.</summary>
    private static void AllowEditing(WordprocessingDocument doc, IEnumerable<OpenXmlElement> roots)
    {
        var settings = doc.MainDocumentPart.DocumentSettingsPart?.Settings;
        settings?.RemoveAllChildren<DocumentProtection>();
        settings?.RemoveAllChildren<WriteProtection>();
        foreach (var root in roots)
            foreach (var locked in root.Descendants<Lock>().ToList())
                locked.Remove();
        var custom = doc.CustomFilePropertiesPart?.Properties;
        foreach (var property in custom?.Elements<DocumentFormat.OpenXml.CustomProperties.CustomDocumentProperty>()
                     .Where(p => p.Name?.Value == "_MarkAsFinal").ToList() ?? [])
            property.Remove();
    }

    private static void ExpandLoops(OpenXmlElement root, ContractRenderContext ctx, IReadOnlySet<Table> skip)
    {
        foreach (var row in root.Descendants<TableRow>().ToList())
        {
            if (row.Parent is Table parent && skip.Contains(parent)) continue;
            var rowText = string.Concat(row.Descendants<Paragraph>().Select(TextOf));
            var open = Find(rowText).FirstOrDefault(m => m.IsLoop && m.TagBody[0] == '#');
            if (open is null) continue;
            var list = open.TagBody[1..].Trim();
            var items = ctx.Rows(list);
            foreach (var item in items)
            {
                var clone = (TableRow)row.CloneNode(true);
                foreach (var p in clone.Descendants<Paragraph>().ToList())
                    FillParagraph(p, item);
                row.InsertBeforeSelf(clone);
            }
            row.Remove();
        }
    }

    private static void FillParagraph(Paragraph p, Func<string, string, string> resolve)
    {
        var text = TextOf(p);
        if (!text.Contains("{{")) return;
        foreach (var m in Enumerable.Reverse(Find(text)))
        {
            if (!m.IsTag) continue;
            if (m.IsLoop) { ReplaceRange(p, m.Start, m.Length, ""); continue; }
            var colon = m.TagBody.IndexOf(':');
            var name = (colon < 0 ? m.TagBody : m.TagBody[..colon]).Trim();
            var arg = colon < 0 ? null : m.TagBody[(colon + 1)..].Trim();
            var value = resolve(name, arg);
            ReplaceRange(p, m.Start, m.Length, string.IsNullOrWhiteSpace(value) ? Blank : value);
        }
    }
}
