using System.Text.RegularExpressions;
using Studio.Application.Features.Help.Faq;
using Studio.Domain.Entities.Help;
using Studio.Infrastructure.Persistence.Seed;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Help;

public class FaqSearchTests
{
    private static readonly List<IReadOnlyList<SearchField>> Documents =
        FaqSeed.Items.Select(x => FaqRules.SearchFields(x.Question, x.Keywords, x.Answer)).ToList();

    private static List<int> Search(string q) => PersianSearch.Rank(q, Documents).Select(x => FaqSeed.Items[x.Index].Id).ToList();

    [Fact]
    public void Every_first_question_finds_itself_first()
    {
        var wrong = FaqSeed.Items.Where(x => Search(x.Question).FirstOrDefault() != x.Id)
            .Select(x => $"{x.Id} «{x.Question}» → {string.Join(",", Search(x.Question).Take(3))}").ToList();
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }

    /// <summary>What people really type: no exact words, no punctuation, colloquial endings, Arabic letters, slips. The answer must be in the first three.</summary>
    [Theory]
    [InlineData("چطور خدماتمو اضافه کنم", 2)]
    [InlineData("اضافه کردن محصول جدید", 2)]
    [InlineData("چطور فاکتور بزنم", 31)]
    [InlineData("ثبت فاكتور", 31)]
    [InlineData("مبلغ بیعانه رو چجوری عوض کنم", 19)]
    [InlineData("تغییر پیش‌پرداخت", 19)]
    [InlineData("قیمت آلبوم رو تغییر بدم", 3)]
    [InlineData("گرون کردن همه قیمتا", 4)]
    [InlineData("کنسل کردن نوبت", 12)]
    [InlineData("نوبت مشتری رو جابجا کنم", 11)]
    [InlineData("وقت خالی", 13)]
    [InlineData("روز جمعه تعطیل کنم", 15)]
    [InlineData("لینک پرداخت بفرستم", 22)]
    [InlineData("چک برگشت خورد", 27)]
    [InlineData("کی بدهکاره", 28)]
    [InlineData("لیست بدهکارا", 28)]
    [InlineData("پرینت فاکتور", 35)]
    [InlineData("تخفیف به مشتری", 33)]
    [InlineData("شماره موبایل مشتری عوض شده", 42)]
    [InlineData("خروجی excel مشتریا", 45)]
    [InlineData("پیامک نرفته", 56)]
    [InlineData("ارسال پیامک گروهی", 55)]
    [InlineData("پیامک تولد", 59)]
    [InlineData("منشی جدید اضافه کنم", 61)]
    [InlineData("رمزمو عوض کنم", 63)]
    [InlineData("حقوق پرسنل", 66)]
    [InlineData("فروش این ماه", 67)]
    [InlineData("لوگوی خودمو بذارم رو فاکتور", 38)]
    [InlineData("قرارداد word", 39)]
    [InlineData("نظرسنجی", 75)]
    [InlineData("پشتیبانی", 76)]
    [InlineData("کارمندم رمزشو یادش رفته", 62)]
    [InlineData("پول گرفتم کجا ثبت کنم", 24)]
    [InlineData("سایت نوبت نشون نمیده", 73)]
    public void Everyday_wording_finds_the_answer(string q, int id)
    {
        var hits = Search(q);
        Assert.True(hits.Take(3).Contains(id), $"{q} → {string.Join(",", hits.Take(6))}");
    }

    [Theory]
    [InlineData("چطور کنم")]
    [InlineData("؟؟!")]
    [InlineData("")]
    [InlineData("بلیط هواپیما مشهد")]
    [InlineData("qwerty zxcvb")]
    public void No_answer_is_better_than_a_wrong_one(string q) => Assert.Empty(Search(q));

    [Fact]
    public void Letters_digits_and_marks_have_one_spelling()
        => Assert.Equal(PersianSearch.Normalize("كيك‌هاي ۱۲ آبان"), PersianSearch.Normalize("کیک های 12 ابان"));
}

public class FaqSeedTests
{
    [Fact]
    public void Texts_fit_and_ids_are_unique()
    {
        Assert.Equal(FaqSeed.Items.Length, FaqSeed.Items.Select(x => x.Id).Distinct().Count());
        Assert.Equal(FaqSeed.Items.Length, FaqSeed.Items.Select(x => x.Question).Distinct().Count());
        Assert.All(FaqSeed.Categories, c => Assert.InRange(c.Title.Length, 1, FaqCategory.TitleMaxLength));
        Assert.All(FaqSeed.Items, x =>
        {
            Assert.Contains(FaqSeed.Categories, c => c.Id == x.CategoryId);
            // The rules an admin's edit has to pass hold for the first texts too.
            var check = new SaveFaqItemCommandValidator().Validate(new SaveFaqItemCommand(x.Id, x.CategoryId, x.Question, x.Answer, x.Keywords,
                [.. x.Links], x.IsPopular, true));
            Assert.True(check.IsValid, x.Id + ": " + string.Join(" ", check.Errors));
            Assert.True((FaqRules.LinksJson(x.Links)?.Length ?? 0) <= FaqItem.LinksMaxLength);
            Assert.DoesNotMatch(new Regex("[يك]"), x.Question + x.Answer);
        });
        Assert.All(FaqSeed.Categories, c => Assert.Contains(FaqSeed.Items, x => x.CategoryId == c.Id));
    }
}

public class FaqRulesTests
{
    [Theory]
    [InlineData("Products.aspx", true)]
    [InlineData("BasicData.aspx?type=85&show=bd-add", true)]
    [InlineData("SiteSettings.aspx#payment", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("https://evil.example/Products.aspx", false)]
    [InlineData("//evil.example/a.aspx", false)]
    [InlineData("Panels/Admin/ManageTenants.aspx", false)]
    [InlineData("../Products.aspx", false)]
    [InlineData("Products.aspx?x=\"><script>", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Links_lead_to_a_page_of_the_panel_only(string? url, bool valid) => Assert.Equal(valid, FaqRules.IsPageUrl(url!));

    [Fact]
    public void Unsafe_or_broken_stored_links_are_dropped()
    {
        Assert.Empty(FaqRules.Links("not json"));
        Assert.Equal("Cost.aspx", Assert.Single(FaqRules.Links("""[{"text":"a","url":"javascript:x"},{"text":"b","url":"Cost.aspx"},null]""")).Url);
    }
}

public class FaqCommandTests
{
    private static SaveFaqItemCommand Item(string question, int category, int id = 0, bool active = true)
        => new(id, category, question, "جواب", null!, [new FaqLink("هزینه‌ها", "Cost.aspx")], false, active, SavedBy: "admin");

    private static async Task<int> Category(Studio.Application.Common.IStudioUnitOfWork uow, string title, bool active = true, int id = 0)
    {
        var saved = await new SaveFaqCategoryCommandHandler(uow).Handle(new(id, title, active), default);
        Assert.True(saved.Success, saved.Message);
        return saved.Data;
    }

    [Fact]
    public async Task Staff_see_active_questions_of_active_categories_in_the_admins_order()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var save = new SaveFaqItemCommandHandler(uow, null!, TimeProvider.System);
        int a = await Category(uow, "الف"), b = await Category(uow, "ب"), off = await Category(uow, "خاموش", active: false);
        var ids = new List<int>();
        foreach (var command in new[] { Item("یک", a), Item("دو", a), Item("سه", b), Item("چهار", off), Item("پنج", b, active: false) })
            ids.Add((await save.Handle(command, default)).Data);

        Assert.True((await new ReorderFaqCategoriesCommandHandler(uow).Handle(new([b, off, a]), default)).Success);
        Assert.True((await new ReorderFaqItemsCommandHandler(uow).Handle(new(a, [ids[1], ids[0]]), default)).Success);

        var list = (await new GetFaqListQueryHandler(uow).Handle(new(), default)).Data;
        Assert.Equal(["ب", "الف"], list.Categories.Select(x => x.Title));
        Assert.Equal(["سه", "دو", "یک"], list.Items.Select(x => x.Question));
        Assert.Equal("Cost.aspx", list.Items[0].Links.Single().Url);
        Assert.Equal(5, (await new GetFaqAdminQueryHandler(uow).Handle(new(), default)).Data.Items.Count);

        // A list read before someone else's change is refused.
        Assert.False((await new ReorderFaqItemsCommandHandler(uow).Handle(new(a, [ids[1]]), default)).Success);
    }

    [Fact]
    public async Task Duplicates_and_full_categories_are_refused()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var save = new SaveFaqItemCommandHandler(uow, null!, TimeProvider.System);
        var a = await Category(uow, "الف");
        Assert.False((await new SaveFaqCategoryCommandHandler(uow).Handle(new(0, " الف ", true), default)).Success);
        var id = (await save.Handle(Item("یک", a), default)).Data;
        Assert.False((await save.Handle(Item(" یک ", a), default)).Success);
        Assert.True((await save.Handle(Item("یک", a, id), default)).Success);
        Assert.False((await save.Handle(Item("دو", 999999), default)).Success);
        Assert.False((await new DeleteFaqCategoryCommandHandler(uow).Handle(new(a), default)).Success);
        Assert.True((await new DeleteFaqItemCommandHandler(uow).Handle(new(id), default)).Success);
        Assert.True((await new DeleteFaqCategoryCommandHandler(uow).Handle(new(a), default)).Success);
    }
}
