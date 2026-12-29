using System.Text;

namespace Studio.Application.Features.Help.Faq;

/// <summary>A text of a searchable document and how much a match in it counts (0..1).</summary>
public sealed record SearchField(string Text, double Weight);

public sealed record SearchHit(int Index, double Score, int BestField);

/// <summary>
/// Finds short Persian documents from a question written in everyday words. Words that carry no meaning in a "how do I"
/// question are ignored, everyday synonyms count as one word, endings («خدماتمو») and one-letter slips are tolerated, and a rare word
/// weighs more than a common one. Pure and in memory: the corpus is a few hundred rows.
/// </summary>
public static class PersianSearch
{
    /// <summary>Share of the question's weight a document must cover to count as an answer.</summary>
    private const double Threshold = 0.5;

    private const double UnknownWordWeight = 0.6;

    /// <summary>Two-word forms joined before splitting, so they behave as one word. Declared first: Normalize needs it while the lists below are built.</summary>
    private static readonly (string From, string To)[] Phrases =
    [
        ("پیش پرداخت", "پیشپرداخت"), ("علی الحساب", "علیالحساب"), ("اس ام اس", "اساماس"), ("کلمه عبور", "کلمهعبور"), ("رمز عبور", "رمز"),
        ("نوبت دهی", "نوبتدهی"), ("وب سایت", "وبسایت"), ("کارت خوان", "کارتخوان"), ("کارت خون", "کارتخون"), ("حق الزحمه", "حقالزحمه"),
        ("صورت حساب", "صورتحساب"), ("پی دی اف", "پیدیاف"), ("جا به جا", "جابجا"), ("جا بجا", "جابجا"), ("غیر فعال", "غیرفعال")
    ];

    private static readonly HashSet<string> StopWords = Words("""
        از به با در را رو و یا که تا هم اگر اگه این آن اون همین همان یک یه برای برا واسه بر بی
        من ما مال خود خودم خودمان خودمون شما ام است هست هستم هستند بود بوده باشد باشه نیست
        چطور چطوری چگونه چجوری چه جور جوری طور طوری چی چیه چیست چیکار چکار کجا کجاست کجاس کدام کدوم چرا آیا کی
        می نمی میشه میشود میشم شد شده شود شدن شدم نشد نمیشه
        کنم کنیم کنید کنه کند بکنم نکنم کن کردن کرد کردم کرده کرده‌ام کار کاری
        میده میدهد نمیده نمیدهد دهد میدم بدم بدهم بدهیم بده دادن داد دادم بزنم بزن زدن زدم بگذارم بذارم بذاریم گذاشتن بگیرم گرفتن بیارم بیاورم ببرم
        دارم داریم دارد داره ندارم ندارد نداره دارید
        باید میخوام میخواهم خواهم خوام خواستم میتونم میتوانم تونم توانم بتونم نمیتونم
        لطفا سلام ممنون مرسی خواهش ببخشید
        توی تو داخل روی ها های هایم هام ی اش ات مو
        """);

    /// <summary>First word of a line is the canonical one.</summary>
    private static readonly Dictionary<string, string> Synonyms = Groups("""
        بیعانه ودیعه پیشپرداخت علیالحساب
        لغو کنسل کنسلی کنسله لغوش
        حذف پاک حذفش
        تغییر ویرایش عوض اصلاح ادیت آپدیت تعویض درست
        ثبت اضافه افزودن ایجاد تعریف بسازم بساز ساختن ساخت بنویسم وارد جدید تازه بزنیم درج
        خدمات خدمت محصول محصولات کالا کالاها سرویس پکیج
        قیمت نرخ تعرفه
        مشتری خانواده مشتریان مشتریها مراجع
        پیامک اساماس پیام sms مسیج
        رمز پسورد گذرواژه کلمهعبور password
        پرسنل کارمند همکار کارکنان نیرو کارمندان همکاران همکاری
        پرداخت دریافت واریز پرداختی دریافتی واریزی تسویه پول
        نوبت وقت رزرو نوبتدهی رزور
        فاکتور صورتحساب
        تخفیف آف
        شعبه لوکیشن
        بدهکار بدهی بدهکاران طلب بدهکارند بدهکارها بدهکاری مانده
        هزینه خرج مخارج هزینهها
        مرحله وضعیت
        دسترسی مجوز
        چاپ پرینت پیدیاف pdf
        حقوق دستمزد حقالزحمه
        پورسانت کمیسیون
        کارتخوان پوز کارتخون
        گزارش آمار
        سایت وبسایت وب website
        لوگو آرم
        انتقال جابجا جابجایی
        غیرفعال خاموش
        فعال روشن
        خطا ارور مشکل باگ
        عکاس عکاسان
        بیمارستان زایشگاه
        برچسب تگ
        نشان نشون نمایش
        آنلاین اینترنتی درگاه
        تعطیل تعطیلی تعطیلات
        """);

    private static readonly string[] Endings =
    [
        "هایمان", "هایشان", "هامون", "هاشون", "هایم", "هایش", "هامو", "هاشو", "های", "هام", "هاش", "ها",
        "مون", "تون", "شون", "مو", "تو", "شو", "رو", "ات", "ام", "اش", "م", "ش", "ت", "ی", "و"
    ];

    /// <summary>One spelling for the letters, digits and marks that people type differently.</summary>
    public static string Normalize(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";
        var sb = new StringBuilder(text.Length);
        foreach (var c in text.ToLowerInvariant())
        {
            var n = c switch
            {
                'ي' or 'ى' or 'ئ' => 'ی',
                'ك' => 'ک',
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ؤ' => 'و',
                'ة' or 'ۀ' or 'ە' => 'ه',
                >= '۰' and <= '۹' => (char)('0' + (c - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (c - '٠')),
                _ => c
            };
            // Harakat, the hamza above and the tatweel are dropped; everything that is not a letter or digit (ZWNJ too) splits words.
            if (n is (>= '\u064B' and <= '\u0655') or '\u0670' or '\u0640')
                continue;
            sb.Append(char.IsLetterOrDigit(n) ? n : ' ');
        }
        var clean = " " + string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)) + " ";
        foreach (var (from, to) in Phrases)
            clean = clean.Replace(from, to);
        return clean.Trim();
    }

    /// <summary>The meaningful words, each in its canonical form.</summary>
    public static List<string> Tokens(string text)
        => Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => !StopWords.Contains(x))
            .Select(Canonical)
            .Distinct()
            .ToList();

    /// <summary>Documents that answer the question, best first. Empty when the question holds no meaningful word.</summary>
    public static List<SearchHit> Rank(string question, IReadOnlyList<IReadOnlyList<SearchField>> documents)
    {
        var query = Tokens(question);
        if (query.Count == 0 || documents.Count == 0)
            return [];

        var words = documents.Select(d => d.Select(f => Tokens(f.Text)).ToList()).ToList();
        // match[doc][field][query word]
        var match = words.Select(d => d.Select(field => query.Select(q => field.Count == 0 ? 0 : field.Max(w => Similarity(q, w))).ToArray()).ToList()).ToList();

        var weights = query.Select((_, i) =>
        {
            var found = match.Count(d => d.Any(f => f[i] > 0));
            return found == 0 ? UnknownWordWeight * Math.Log(1 + documents.Count) : Math.Log(1 + (double)documents.Count / found);
        }).ToArray();
        var total = weights.Sum();

        var asked = Normalize(question);
        var hits = new List<SearchHit>();
        for (var d = 0; d < documents.Count; d++)
        {
            double covered = 0, score = 0;
            for (var i = 0; i < query.Count; i++)
            {
                covered += weights[i] * match[d].Max(f => f[i]);
                score += weights[i] * documents[d].Select((f, n) => f.Weight * match[d][n][i]).Max();
            }
            if (covered / total < Threshold)
                continue;
            var best = Enumerable.Range(0, documents[d].Count).OrderByDescending(n => query.Select((_, i) => weights[i] * match[d][n][i]).Sum()).First();
            // Of two equal matches the shorter text is the closer one; the very same sentence always wins.
            var same = asked == Normalize(documents[d][0].Text) ? 1 : 0;
            hits.Add(new SearchHit(d, score / total + same - 0.002 * words[d][0].Count, best));
        }
        return hits.OrderByDescending(x => x.Score).ThenBy(x => x.Index).ToList();
    }

    private static double Similarity(string a, string b)
    {
        if (a == b)
            return 1;
        var (s, l) = a.Length <= b.Length ? (a, b) : (b, a);
        if (l.StartsWith(s, StringComparison.Ordinal) && (s.Length >= 4 ? l.Length - s.Length <= 3 : s.Length == 3 && l.Length - s.Length <= 1))
            return 0.85;
        return s.Length >= 5 && OneSlip(s, l) ? 0.7 : 0;
    }

    /// <summary>One letter added, missing or replaced.</summary>
    private static bool OneSlip(string s, string l)
    {
        if (l.Length - s.Length > 1)
            return false;
        var i = 0;
        while (i < s.Length && s[i] == l[i])
            i++;
        return s.Length == l.Length
            ? string.CompareOrdinal(s, i + 1, l, i + 1, s.Length) == 0
            : string.CompareOrdinal(s, i, l, i + 1, l.Length) == 0;
    }

    private static string Canonical(string word)
    {
        if (Synonyms.TryGetValue(word, out var canonical))
            return canonical;
        foreach (var ending in Endings)
            if (word.Length - ending.Length >= 3 && word.EndsWith(ending, StringComparison.Ordinal)
                && Synonyms.TryGetValue(word[..^ending.Length], out canonical))
                return canonical;
        return word;
    }

    private static HashSet<string> Words(string text)
        => Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);

    private static Dictionary<string, string> Groups(string text)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var words = Normalize(line).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
                map.TryAdd(word, words[0]);
        }
        return map;
    }
}
