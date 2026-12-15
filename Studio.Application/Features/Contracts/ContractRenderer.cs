using System.Globalization;
using Studio.Domain.Entities.Contracts;

namespace Studio.Application.Features.Contracts;

/// <summary>مقدارگیر چاپ: نام برچسب → متن قالب‌بندی‌شده، با فیلدهای سامانه، دستی و ردیف‌های اقلام.</summary>
public static class ContractRenderer
{
    public static ContractRenderContext Build(ContractProjectData data, IEnumerable<ContractTemplateField> fields, IReadOnlyDictionary<string, string> manual)
    {
        var manualByTag = fields.Where(f => f.Mode == "manual" && f.ManualTag != null)
            .GroupBy(f => ContractFieldCatalog.Norm(f.ManualTag)).ToDictionary(g => g.Key, g => g.First());
        var manualNorm = manual.GroupBy(x => ContractFieldCatalog.Norm(x.Key)).ToDictionary(g => g.Key, g => g.Last().Value);

        string Scalar(string name, string arg)
        {
            var n = ContractFieldCatalog.Norm(name);
            if (manualByTag.TryGetValue(n, out var mf))
                return manualNorm.TryGetValue(n, out var mv) && !string.IsNullOrWhiteSpace(mv) ? mv : mf.ManualDefault;

            var fmt = ContractFormatter.ApiFormatOfToken(arg);
            if ((n == "تعداد" || n == "نرخ") && !string.IsNullOrWhiteSpace(arg) && fmt == null)
            {
                var item = data.Items.FirstOrDefault(i => ContractFieldCatalog.Norm(i["title"]) == ContractFieldCatalog.Norm(arg));
                return item == null ? null : ItemValue(item, n == "تعداد" ? "count" : "price", null);
            }
            var key = ContractFieldCatalog.DynamicKeyOfTag(name) ?? ContractFieldCatalog.FindByTag(name)?.Key;
            if (key == null || !data.Values.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw)) return null;
            return Format(raw, ContractFieldCatalog.TypeOf(key), fmt, data.IsToman);
        }

        string ItemValue(Dictionary<string, string> item, string col, string fmt)
        {
            item.TryGetValue(col, out var raw);
            if (string.IsNullOrWhiteSpace(raw)) return null;
            return col switch
            {
                "price" or "total" => Format(raw, "money", fmt, data.IsToman),
                "count" => Format(raw, "number", fmt, data.IsToman),
                _ => ContractFormatter.ToPersianDigits(raw)
            };
        }

        return new ContractRenderContext
        {
            Scalar = Scalar,
            Rows = list =>
            {
                var l = ContractFieldCatalog.Norm(list);
                if (l != "اقلام" && l != "items") return [];
                return data.Items.Select(item => (Func<string, string, string>)((name, arg) =>
                    ContractFieldCatalog.ItemColumns.TryGetValue(ContractFieldCatalog.Norm(name), out var col)
                        ? ItemValue(item, col, ContractFormatter.ApiFormatOfToken(arg))
                        : Scalar(name, arg))).ToList();
            }
        };
    }

    public static string Format(string raw, string type, string fmt, bool isToman)
    {
        switch (type)
        {
            case "money":
                return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var m) ? ContractFormatter.Money(m, fmt, isToman) : null;
            case "number":
                return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var n) ? ContractFormatter.Number(n, fmt) : null;
            case "date":
                return ContractFormatter.Date(raw, fmt) ?? ContractFormatter.ToPersianDigits(raw);
            default:
                return ContractFormatter.ToPersianDigits(raw);
        }
    }
}
