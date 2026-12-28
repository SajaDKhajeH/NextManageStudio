using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Families.Occasions;
using Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>Opt-in: the greetings from template to SMS on SQL Server, with a fake transport, in a rolled back transaction.</summary>
public class OccasionSmsIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class FakeSender(List<(int Tenant, string Mobile, string Text)> sent) : ISmsSender
    {
        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            sent.Add((tenantId, receiver, text));
            return Task.FromResult(Result<SendSmsResult>.Failed("fake"));
        }

        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
            => throw new NotSupportedException();
    }

    [Fact]
    public async Task Greetings_are_planned_rendered_and_sent_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("occasion test", "09120000000", $"occ-{Guid.NewGuid():N}"[..20] + ".test", "occasion test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);
            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");

            var templates = await db.Set<NotificationTemplate>().Where(x => x.TenantId == tenantId).ToListAsync();
            var wedding = templates.Single(x => x.Key == NotificationTemplateKeys.WeddingAnniversary);
            Assert.False(wedding.Active);
            Assert.All(templates.Where(x => OccasionRules.AllowsLeadDays(x.Key)), x => Assert.Equal(5, x.SendDaysToEvent));

            var today = "1405/07/10".ToMiladi();
            Person Parent(string first, string mobile, string? birth) => new()
            {
                FirstName = first, LastName = "رضایی", Mobile = mobile, BirthDate = birth, BirthDateMiladi = birth?.ToMiladi(), CreatedById = admin.Id
            };
            var family = new Family
            {
                Title = "رضایی", Active = true, Address = "", CreatedById = admin.Id,
                MarriageDate = "1398/07/15", MarriageDateMiladi = "1398/07/15".ToMiladi(),
                Father = Parent("علی", "09121111111", "1365/07/10"), Mother = Parent("سارا", "09122222222", null)
            };
            // No wedding date, no birth dates: never greeted, never fails.
            db.Add(new Family { Title = "خالی", Active = true, Address = "", CreatedById = admin.Id, Mother = Parent("مینا", "09123333333", null) });
            db.Add(family);
            await db.SaveChangesAsync();
            foreach (var (name, birth) in new[] { ("نیکا", "1405/04/10"), ("نیما", "1405/04/10"), ("آوا", "1402/07/10"), ("سام", "1405/04/16") })
                db.Add(new Child { FamilyId = family.Id, FirstName = name, BirthDate = birth, BirthDateMiladi = birth.ToMiladi(), CreatedById = admin.Id });
            await db.SaveChangesAsync();

            var update = new UpdateTemplateCommandHandler(uow);
            Task<Result<long>> Save(NotificationTemplate t, string text, int days, bool father = true, bool mother = true)
                => update.Handle(new UpdateTemplateCommand(t.Id, t.Title, text, "", days, 0, father, mother, true, null), default);
            var tooFar = await Save(wedding, "x", 11);
            Assert.False(tooFar.Success);
            Assert.Equal(ErrorType.Validation, tooFar.ErrorType);
            Assert.True((await Save(wedding, "سالگرد {{نام مرد}} و {{نام بانو}}", 4)).Success);
            var third = templates.Single(x => x.Key == NotificationTemplateKeys.Mahgard._3);
            Assert.True((await Save(third, "سه ماهگی {{نام فرزند}} {{عنوان خانواده}}", 0, father: false)).Success);
            Assert.True((await Save(templates.Single(x => x.Key == NotificationTemplateKeys.Mahgard.Year), "تولد {{نام فرزند}}", 0, father: false)).Success);
            Assert.True((await Save(templates.Single(x => x.Key == NotificationTemplateKeys.FatherBirthDate), "تولد {{نام مرد}}", 0)).Success);

            var sent = new List<(int Tenant, string Mobile, string Text)>();
            var delivery = new OccasionSmsDelivery(uow, new OccasionSmsPlanner(uow), new NotificationTemplateRenderer(), new FakeSender(sent));
            async Task<string[]> RunAsync(DateTime day)
            {
                sent.Clear();
                await delivery.SendDueAsync(day, default);
                return sent.Where(x => x.Tenant == tenantId).Select(x => $"{x.Mobile} {x.Text}").Order(StringComparer.Ordinal).ToArray();
            }

            // Twins and an older sibling on one day each get their own message; the wedding is one day out of the window.
            Assert.Equal(
            [
                "09121111111 تولد علی رضایی",
                "09122222222 تولد آوا", "09122222222 سه ماهگی نیما رضایی", "09122222222 سه ماهگی نیکا رضایی"
            ], await RunAsync(today));
            Assert.Empty(await RunAsync(today));

            // Four days before the wedding date: both parents, once, also when the studio then changes the number of days.
            string[] both = ["09121111111 سالگرد علی رضایی و سارا رضایی", "09122222222 سالگرد علی رضایی و سارا رضایی"];
            Assert.Equal(both, await RunAsync(today.AddDays(1)));
            Assert.True((await Save(wedding, "متن تازه", 0)).Success);
            Assert.Empty(await RunAsync(today.AddDays(5)));

            // The fourth child, two days early; siblings greeted days ago do not hold the message back.
            Assert.True((await Save(third, "سه ماهگی {{نام فرزند}}", 2, father: false)).Success);
            Assert.Equal(["09122222222 سه ماهگی سام"], await RunAsync(today.AddDays(4)));
            // Next year the wedding is greeted again.
            Assert.Contains("09121111111 متن تازه", await RunAsync("1406/07/15".ToMiladi()));
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
