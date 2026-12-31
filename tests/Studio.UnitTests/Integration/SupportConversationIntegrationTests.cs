using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Help.Faq;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Persistence.Seed;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The report conversation against a real SQL Server: internal notes, ownership, the platform admin writing into another
/// studio, unread state and the reply quota. Opt-in like the other integration tests (<c>STUDIO_INTEGRATION_DB</c>);
/// it creates and drops its own database.
/// </summary>
public class SupportConversationIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Studio1 = 1;
    private const int OtherDomain = 2;

    private sealed class Tenancy(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = id };
    }

    private sealed class Person(Roles role, long userId) : ICurrentUserService
    {
        public long UserId => userId;
        public long UserRoleId => userId == 0 ? 0 : 1;
        public Roles Role => role;
        public bool IsStaffTeam => userId != 0;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("کاربر تست");
    }

    private sealed class Monitor(SupportTicketOptions value) : IOptionsMonitor<SupportTicketOptions>
    {
        public SupportTicketOptions CurrentValue => value;
        public SupportTicketOptions Get(string name) => value;
        public IDisposable? OnChange(Action<SupportTicketOptions, string?> listener) => null;
    }

    private sealed class Ctx(string connection, ICurrentUserService user, int tenantId) : IAsyncDisposable
    {
        public StudioDbContext Db { get; } = new(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection)
            .AddInterceptors(new Studio.Infrastructure.Persistence.Interceptors.TenantIntegrityInterceptor()).Options,
            user, new Tenancy(tenantId));
        public StudioUnitOfWork Uow => new(Db, NullLogger<StudioUnitOfWork>.Instance);
        public SupportTicketStore Store => new(Db);
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    [Fact]
    public async Task Conversation_against_a_real_database()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var name = "StudioSupport_" + Guid.NewGuid().ToString("N")[..8];
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
        var reporter = new Person(Roles.Admin, 1);
        var colleague = new Person(Roles.Secretary, 999);
        var platform = new Person(Roles.Admin, 0);
        var options = new Monitor(new SupportTicketOptions { Enabled = true, RepliesPerUserPer10Minutes = 2 });

        await using var setup = new Ctx(connection, reporter, Studio1);
        try
        {
            await setup.Db.Database.MigrateAsync();

            long id;
            await using (var c = new Ctx(connection, reporter, Studio1))
            {
                var created = await new CreateSupportTicketCommandHandler(c.Uow, c.Store, reporter, new Tenancy(Studio1), options,
                        TimeProvider.System, NullLogger<CreateSupportTicketCommandHandler>.Instance)
                    .Handle(new CreateSupportTicketCommand(Guid.NewGuid(), "خطا", null!, SupportSeverity.Blocking, "/a", "1", "ua", "1x1",
                        null!, []), default);
                Assert.True(created.Success, created.Message);
                id = created.Data.Id;
            }

            // The platform admin is signed in on another studio's domain.
            async Task SupportSays(string text, bool isInternal, Guid requestId)
            {
                await using var c = new Ctx(connection, platform, OtherDomain);
                var sent = await new ReplyAsSupportCommandHandler(c.Uow, c.Store, TimeProvider.System)
                    .Handle(new ReplyAsSupportCommand(id, text, isInternal, requestId, "ops"), default);
                Assert.True(sent.Success, sent.Message);
            }

            async Task<Studio.Application.Common.Result> UserSays(Person who)
            {
                await using var c = new Ctx(connection, who, Studio1);
                return await new ReplyToSupportTicketCommandHandler(c.Uow, c.Store, who, new Tenancy(Studio1), options, TimeProvider.System)
                    .Handle(new ReplyToSupportTicketCommand(id, "پاسخ کاربر", Guid.NewGuid()), default);
            }

            async Task<int> Unread()
            {
                await using var c = new Ctx(connection, reporter, Studio1);
                return await c.Store.CountUnreadAsync(reporter.UserId, default);
            }

            await SupportSays("یادداشت داخلی", isInternal: true, Guid.NewGuid());
            Assert.Equal(0, await Unread());
            var repeated = Guid.NewGuid();
            await SupportSays("پاسخ پشتیبانی", isInternal: false, repeated);
            await SupportSays("پاسخ پشتیبانی", isInternal: false, repeated);
            Assert.Equal(1, await Unread());

            await using (var c = new Ctx(connection, reporter, Studio1))
            {
                foreach (var thread in new[] { await c.Store.GetThreadAsync(id, reporter.UserId, default), await c.Store.GetThreadAsync(id, null, default) })
                {
                    var message = Assert.Single(thread!.Messages);
                    Assert.Equal("پاسخ پشتیبانی", message.Text);
                    Assert.Equal("پشتیبانی", message.SenderName);
                }
                var all = await c.Store.GetDetailAnyTenantAsync(id, default);
                Assert.Equal(2, all!.Messages.Count);

                var revision = (await c.Store.GetThreadAsync(id, reporter.UserId, default))!.Revision;
                var read = await new MarkSupportReadCommandHandler(c.Uow, c.Store, reporter).Handle(new(id, revision), default);
                Assert.True(read.Success, read.Message);
            }
            Assert.Equal(0, await Unread());

            // A colleague and another studio get nothing.
            await using (var c = new Ctx(connection, colleague, Studio1))
            {
                Assert.Null(await c.Store.GetThreadAsync(id, colleague.UserId, default));
                Assert.Empty((await c.Store.ListAsync(colleague.UserId, 0, 20, default)).Items);
                Assert.Single((await c.Store.ListAsync(null, 0, 20, default)).Items);
            }
            await using (var c = new Ctx(connection, reporter, OtherDomain))
            {
                Assert.Null(await c.Store.GetThreadAsync(id, null, default));
                Assert.Empty((await c.Store.ListAsync(null, 0, 20, default)).Items);
            }
            Assert.False((await UserSays(colleague)).Success);

            Assert.True((await UserSays(reporter)).Success);
            await using (var c = new Ctx(connection, platform, OtherDomain))
                Assert.True((await c.Store.GetDetailAnyTenantAsync(id, default))!.Messages.Count == 3
                    && (await c.Store.SearchAllTenantsAsync(new(null, null, null, 0, 20), default)).Items.Single().AwaitingSupport);
            Assert.True((await UserSays(reporter)).Success);
            Assert.False((await UserSays(reporter)).Success); // quota

            await using (var c = new Ctx(connection, platform, OtherDomain))
                Assert.True((await new SetSupportTicketStatusCommandHandler(c.Uow, c.Store, TimeProvider.System)
                    .Handle(new(id, SupportTicketStatus.Closed, "حل شد", "ops"), default)).Success);
            Assert.Equal(1, await Unread());
            options.CurrentValue.RepliesPerUserPer10Minutes = 20;
            Assert.False((await UserSays(reporter)).Success); // closed
        }
        finally
        {
            await setup.Db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>From the FAQ: a question without an answer goes to support; the admin turns it into an entry and the asker gets the answer.</summary>
    [Fact]
    public async Task A_question_becomes_an_answered_faq_entry_against_a_real_database()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var name = "StudioFaq_" + Guid.NewGuid().ToString("N")[..8];
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
        var asker = new Person(Roles.Secretary, 1);
        var platform = new Person(Roles.Admin, 0);
        var options = new Monitor(new SupportTicketOptions { Enabled = true });

        await using var setup = new Ctx(connection, asker, Studio1);
        try
        {
            await setup.Db.Database.MigrateAsync();

            // The migration wrote the first questions, readable and in order.
            var list = (await new GetFaqListQueryHandler(setup.Uow).Handle(new(), default)).Data;
            // Later migrations add questions of their own.
            var seeded = list.Items.Where(x => FaqSeed.Items.Any(s => s.Question == x.Question)).ToList();
            Assert.Equal(FaqSeed.Items.Select(x => x.Question), seeded.Select(x => x.Question));
            Assert.Equal(FaqSeed.Items.Select(x => x.Answer), seeded.Select(x => x.Answer));
            Assert.Equal(FaqSeed.Categories.Select(x => x.Title), list.Categories.Select(x => x.Title));
            Assert.Equal(31, (await new SearchFaqQueryHandler(setup.Uow).Handle(new("چطور فاکتور بزنم"), default)).Data[0]);

            var requestId = Guid.NewGuid();
            async Task<long> Send(SupportTicketKind kind, Guid client)
            {
                await using var c = new Ctx(connection, asker, Studio1);
                var created = await new CreateSupportTicketCommandHandler(c.Uow, c.Store, asker, new Tenancy(Studio1), options,
                        TimeProvider.System, NullLogger<CreateSupportTicketCommandHandler>.Instance)
                    .Handle(new CreateSupportTicketCommand(client, "چطور کارت هدیه بفروشم؟", null!, SupportSeverity.Cosmetic, "/a", "1", "ua", "1x1",
                        null!, [], kind, kind == SupportTicketKind.Question ? 2 : null), default);
                Assert.True(created.Success, created.Message);
                Assert.StartsWith(kind == SupportTicketKind.Question ? "Q-" : "ER-", created.Data.Code);
                return created.Data.Id;
            }
            var question = await Send(SupportTicketKind.Question, requestId);
            Assert.Equal(question, await Send(SupportTicketKind.Question, requestId)); // a retry is the same question
            var report = await Send(SupportTicketKind.Report, Guid.NewGuid());

            async Task<SupportTicketRow[]> Waiting(SupportTicketKind kind, bool? awaiting)
            {
                await using var c = new Ctx(connection, platform, OtherDomain);
                return [.. (await c.Store.SearchAllTenantsAsync(new(null, null, null, 0, 20, kind, awaiting), default)).Items];
            }
            Assert.Equal(question, (await Waiting(SupportTicketKind.Question, true)).Single().Id);
            Assert.Equal(report, (await Waiting(SupportTicketKind.Report, null)).Single().Id);

            var replyId = Guid.NewGuid();
            async Task<Studio.Application.Common.Result<int>> Save(int id, long ticket)
            {
                await using var c = new Ctx(connection, platform, OtherDomain);
                return await new SaveFaqItemCommandHandler(c.Uow, c.Store, TimeProvider.System).Handle(new SaveFaqItemCommand(id, 1,
                    "چطور کارت هدیه بفروشم؟", "از باشگاه مشتریان.", "گیفت کارت", [new FaqLink("باشگاه", "LoyaltyDashboard.aspx")], false, true,
                    ticket, true, replyId, "ops"), default);
            }
            Assert.False((await Save(0, report)).Success); // a report is not a question
            var saved = await Save(0, question);
            Assert.True(saved.Success, saved.Message);
            Assert.True((await Save(saved.Data, question)).Success); // the answer is sent once

            Assert.Empty(await Waiting(SupportTicketKind.Question, true));
            Assert.Equal(saved.Data, (await Waiting(SupportTicketKind.Question, null)).Single().FaqItemId);
            await using (var c = new Ctx(connection, asker, Studio1))
            {
                var thread = await c.Store.GetThreadAsync(question, asker.UserId, default);
                Assert.Equal(SupportTicketKind.Question, thread!.Kind);
                Assert.Contains("از باشگاه مشتریان.", Assert.Single(thread.Messages).Text);
                Assert.Equal(1, await c.Store.CountUnreadAsync(asker.UserId, default));
                Assert.Equal(saved.Data, (await new SearchFaqQueryHandler(c.Uow).Handle(new("فروش کارت هدیه"), default)).Data[0]);
            }
        }
        finally
        {
            await setup.Db.Database.EnsureDeletedAsync();
        }
    }
}
