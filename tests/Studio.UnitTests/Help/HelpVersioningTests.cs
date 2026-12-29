using Studio.Application.Common;
using Studio.Application.Features.Help;
using Studio.Domain.Entities.Help;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Help;

public class HelpVersioningTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    private static SaveHelpDraftCommand Draft(string title, string summary) => new("manageproject", HelpAudience.Staff, "مدیریت پروژه", "ثبت پروژه", 1, true,
        new HelpContent { Summary = summary, Steps = [new HelpTourStep { Target = "save", Title = "ذخیره", Html = "<p>x</p>" }] });

    private static async Task<int> Save(IStudioUnitOfWork uow, string summary)
    {
        var r = await new SaveHelpDraftCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(Draft("t", summary), default);
        Assert.True(r.Success, r.Message);
        return r.Data;
    }

    private static async Task Publish(IStudioUnitOfWork uow)
    {
        var r = await new PublishHelpPageCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(new PublishHelpPageCommand("manageproject"), default);
        Assert.True(r.Success, r.Message);
    }

    [Fact]
    public async Task Draft_is_reused_until_published_then_a_new_version_starts()
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        Assert.Equal(1, await Save(uow, "الف"));
        Assert.Equal(1, await Save(uow, "ب"));
        await Publish(uow);
        Assert.Equal(2, await Save(uow, "ج"));
        await Publish(uow);

        var versions = uow.HelpPageVersions.OrderBy(v => v.VersionNo).ToList();
        Assert.Equal([HelpVersionStatus.Archived, HelpVersionStatus.Published], versions.Select(v => v.Status));
        Assert.Contains("ج", versions[1].ContentJson);
        Assert.Contains("ب", versions[0].ContentJson);
        Assert.All(state.Locks.Where(l => l == "help-pages"), l => Assert.Equal("help-pages", l));
    }

    [Fact]
    public async Task Restore_copies_an_old_version_into_a_new_draft_and_does_not_publish()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        await Save(uow, "قدیمی"); await Publish(uow);
        await Save(uow, "جدید"); await Publish(uow);

        var r = await new RestoreHelpVersionCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(new RestoreHelpVersionCommand("manageproject", 1), default);

        Assert.True(r.Success);
        Assert.Equal(3, r.Data);
        var draft = Assert.Single(uow.HelpPageVersions.Where(v => v.Status == HelpVersionStatus.Draft));
        Assert.Equal(1, draft.RestoredFromVersionNo);
        Assert.Contains("قدیمی", draft.ContentJson);
        Assert.Equal(2, uow.HelpPageVersions.Single(v => v.Status == HelpVersionStatus.Published).VersionNo);
    }

    [Fact]
    public async Task Staff_see_only_published_content()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        await Save(uow, "پیش‌نویس");
        Assert.False((await new GetHelpPageQueryHandler(uow).Handle(new GetHelpPageQuery { PageKey = "manageproject", Audience = HelpAudience.Staff }, default)).Success);
        await Publish(uow);
        await Save(uow, "ویرایش بعدی");

        var page = await new GetHelpPageQueryHandler(uow).Handle(new GetHelpPageQuery { PageKey = "manageproject", Audience = HelpAudience.Staff }, default);
        Assert.True(page.Success);
        Assert.Equal("پیش‌نویس", page.Data.Content.Summary);
        var toc = await new GetHelpTocQueryHandler(uow).Handle(new GetHelpTocQuery(HelpAudience.Staff), default);
        Assert.Single(toc.Data);
    }

    [Fact]
    public async Task Publish_without_a_draft_fails_and_import_creates_drafts_only()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var r = await new PublishHelpPageCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(new PublishHelpPageCommand("none"), default);
        Assert.False(r.Success);

        var file = new HelpExportFile { Pages = [new HelpExportPage { PageKey = "family", Title = "مشتریان", Category = "شروع کار", IsActive = true, Content = new HelpContent { Summary = "x" } }] };
        var imp = await new ImportHelpCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(new ImportHelpCommand(file, false), default);
        Assert.True(imp.Success, imp.Message);
        Assert.Equal(HelpVersionStatus.Draft, Assert.Single(uow.HelpPageVersions).Status);
    }

    [Fact]
    public async Task Search_understands_a_question_in_everyday_words()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        async Task Add(string key, string title, string faq, string body)
        {
            Assert.True((await new SaveHelpDraftCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(new(key, HelpAudience.Staff, title, "دسته", 1, true,
                new HelpContent { Summary = "خلاصهٔ " + title, Faq = [new HelpFaq { Question = faq, Html = $"<p>{body}</p>" }] }), default)).Success);
            Assert.True((await new PublishHelpPageCommandHandler(uow, Clock, new ScheduleNotificationDoubles.User()).Handle(new(key), default)).Success);
        }
        await Add("manageinvoice", "مدیریت فاکتورها", "فاکتور را کجا بسازم؟", "در پروژه، «فاکتور جدید» را بزنید.");
        await Add("cost", "هزینه‌ها", "هزینهٔ اجاره را چطور ثبت کنم؟", "دکمهٔ افزودن هزینه.");

        async Task<List<HelpSearchHitDto>> Search(string q)
            => (await new SearchHelpQueryHandler(uow).Handle(new SearchHelpQuery { Q = q, Audience = HelpAudience.Staff }, default)).Data;

        Assert.Equal("manageinvoice", (await Search("چطور فاکتور ثبت کنم"))[0].PageKey);
        Assert.Equal("cost", (await Search("اجاره"))[0].PageKey);
        Assert.Contains("اجاره", (await Search("اجاره"))[0].Snippet);
        Assert.Equal("cost", Assert.Single(await Search("را چطور")).PageKey); // only common words: the literal text still matches
        Assert.Empty(await Search("هواپیما"));
    }
}
