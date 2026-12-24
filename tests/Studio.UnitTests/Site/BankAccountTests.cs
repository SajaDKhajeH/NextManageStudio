using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Site;
using Studio.Application.Features.Site.BankAccounts;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Site;

public class BankAccountTests
{
    /// <summary>A card number with a valid Luhn check digit.</summary>
    internal static string Card(string first15)
    {
        var sum = 0;
        for (var i = 0; i < 15; i++)
        {
            var d = first15[14 - i] - '0';
            if (i % 2 == 0) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
        }
        return first15 + (10 - sum % 10) % 10;
    }

    /// <summary>An IBAN with valid check digits for the given 22-digit basic number.</summary>
    internal static string Sheba(string bban22)
    {
        var check = 98 - (int)(System.Numerics.BigInteger.Parse(bban22 + "1827" + "00") % 97);
        return $"IR{check:00}{bban22}";
    }

    private const string Bban = "0170000000100324200001";

    [Fact]
    public void Card_numbers_are_checked_with_the_luhn_digit()
    {
        var card = Card("603799189997123");
        Assert.True(BankAccountRules.IsValidCard(card));
        Assert.False(BankAccountRules.IsValidCard(card[..15] + (card[15] == '9' ? '0' : (char)(card[15] + 1))));
        Assert.False(BankAccountRules.IsValidCard("6037"));
        Assert.False(BankAccountRules.IsValidCard("60379918999712ab"));
    }

    [Fact]
    public void Sheba_is_checked_with_mod_97_and_accepts_what_a_customer_types()
    {
        var sheba = Sheba(Bban);
        Assert.True(BankAccountRules.IsValidSheba(sheba));
        Assert.False(BankAccountRules.IsValidSheba(sheba[..25] + (sheba[25] == '9' ? '0' : (char)(sheba[25] + 1))));
        Assert.False(BankAccountRules.IsValidSheba("IR12"));
        Assert.Equal(sheba, BankAccountRules.NormalizeSheba(sheba[2..]));        // without IR
        Assert.Equal(sheba, BankAccountRules.NormalizeSheba(" " + sheba.ToLowerInvariant() + " "));
        Assert.Equal("6037991899971234", BankAccountRules.NormalizeCard("۶۰۳۷ ۹۹۱۸-۹۹۹۷ ۱۲۳۴"));
        Assert.Null(BankAccountRules.NormalizeCard("  "));
    }

    [Fact]
    public void Numbers_are_masked_for_display()
    {
        Assert.Equal("6037 **** **** 1234", BankAccountRules.MaskCard("6037991899971234"));
        Assert.StartsWith("IR", BankAccountRules.MaskSheba(Sheba(Bban)));
        Assert.DoesNotContain("0170000000", BankAccountRules.MaskSheba(Sheba(Bban)));
        Assert.Null(BankAccountRules.MaskCard(null));
    }

    private sealed class Admin(string impersonator = null) : ICurrentUserService
    {
        public long UserId => 7;
        public long UserRoleId => 1;
        public string ImpersonatorUserName => impersonator;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("admin");
    }

    private static (IStudioUnitOfWork Uow, MemoryUow State) Uow(SitePaymentMode? mode = null)
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        uow.Items.Add(new Item { Id = 5, CategoryId = (short)Categories.FundAndBank, Title = "ملی" });
        uow.Items.Add(new Item { Id = 6, CategoryId = (short)Categories.FundAndBank, Title = "ملت" });
        uow.Items.Add(new Item { Id = 9, CategoryId = (short)Categories.Hall, Title = "سالن" });
        if (mode is not null)
            uow.SiteProfiles.Add(new SiteProfile { PaymentMode = mode.Value });
        return (uow, state);
    }

    private static Task<Result> Save(IStudioUnitOfWork uow, long item, string card, string sheba, bool shown = true, string owner = "علی رضایی", string by = null)
        => new SaveBankAccountCommandHandler(uow, new Admin(by)).Handle(new SaveBankAccountCommand(item, owner, card, sheba, shown), default);

    [Fact]
    public async Task Every_change_keeps_the_previous_and_new_values_and_who_made_it()
    {
        var (uow, _) = Uow();
        var card1 = Card("603799189997123");
        var card2 = Card("603799189997124");

        Assert.True((await Save(uow, 5, card1, null)).Success);
        Assert.True((await Save(uow, 5, card2, Sheba(Bban), by: "platform1")).Success);

        var profile = uow.BankAccountProfiles.Single();
        Assert.Equal((card2, Sheba(Bban)), (profile.CardNumber, profile.Sheba));
        var changes = uow.BankAccountChanges.OrderBy(x => x.Id).ToList();
        Assert.Equal(2, changes.Count);
        Assert.Null(changes[0].OldCardNumber);
        Assert.Null(changes[0].OldShownOnSite);
        Assert.Equal((card1, card2, 7L, "platform1"), (changes[1].OldCardNumber, changes[1].NewCardNumber, changes[1].ChangedByUserId, changes[1].ImpersonatedBy));
        Assert.Equal(Sheba(Bban), changes[1].NewSheba);
    }

    [Fact]
    public async Task Saving_the_same_values_again_records_nothing()
    {
        var (uow, _) = Uow();
        var card = Card("603799189997123");
        await Save(uow, 5, card, null);
        Assert.True((await Save(uow, 5, " " + card[..4] + " " + card[4..], null)).Success);
        Assert.Single(uow.BankAccountChanges);
    }

    [Theory]
    [InlineData("6037991899971234", null, "علی", ErrorType.Validation)]      // fails the check digit
    [InlineData(null, null, "علی", ErrorType.Validation)]                   // no number at all
    [InlineData("VALID", "IR000000000000000000000000", "علی", ErrorType.Validation)]
    [InlineData("VALID", null, " ", ErrorType.Validation)]                  // no owner
    public async Task Invalid_accounts_are_refused_and_nothing_is_recorded(string card, string sheba, string owner, ErrorType expected)
    {
        var (uow, _) = Uow();
        var result = await Save(uow, 5, card == "VALID" ? Card("603799189997123") : card, sheba, owner: owner);

        Assert.Equal(expected, result.ErrorType);
        Assert.Empty(uow.BankAccountProfiles);
        Assert.Empty(uow.BankAccountChanges);
    }

    [Fact]
    public async Task Only_a_fund_or_bank_item_can_have_an_account()
    {
        var (uow, _) = Uow();
        Assert.Equal(ErrorType.NotFound, (await Save(uow, 9, Card("603799189997123"), null)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Save(uow, 404, Card("603799189997123"), null)).ErrorType);
        Assert.Empty(uow.BankAccountChanges);
    }

    [Fact]
    public async Task A_studio_that_takes_receipts_cannot_lose_its_last_shown_account()
    {
        var (uow, _) = Uow(SitePaymentMode.Receipt);
        var card = Card("603799189997123");
        Assert.True((await Save(uow, 5, card, null)).Success);

        Assert.Equal(ErrorType.Validation, (await Save(uow, 5, card, null, shown: false)).ErrorType);
        Assert.True(uow.BankAccountProfiles.Single().ShownOnSite);

        Assert.True((await Save(uow, 6, Card("603799189997125"), null)).Success);
        Assert.True((await Save(uow, 5, card, null, shown: false)).Success);
    }

    [Fact]
    public async Task The_list_masks_numbers_and_the_history_shows_the_change_masked()
    {
        var (uow, _) = Uow();
        var card = Card("603799189997123");
        await Save(uow, 5, card, null);

        var list = await new GetBankAccountsQueryHandler(uow).Handle(new GetBankAccountsQuery(), default);
        Assert.Equal(2, list.Count);
        Assert.DoesNotContain(card, System.Text.Json.JsonSerializer.Serialize(list));
        Assert.Equal(BankAccountRules.MaskCard(card), list.Single(x => x.ItemId == 5).CardMasked);
        Assert.False(list.Single(x => x.ItemId == 6).HasDetails);

        var detail = await new GetBankAccountQueryHandler(uow).Handle(new GetBankAccountQuery(5), default);
        Assert.Equal(card, detail.Data.CardNumber);
    }
}

public class SitePaymentTests
{
    private static string Setting(Dictionary<string, string> s, string key) => s.GetValueOrDefault(key);

    [Theory]
    [InlineData("Zarinpal", "MerchentCode", "abc", true)]
    [InlineData("Zarinpal", "Novin_CorporationPin", "abc", false)]  // the other gateway's key does not count
    [InlineData("Novin", "Novin_CorporationPin", "abc", true)]
    [InlineData("Novin", "Novin_CorporationPin", " ", false)]
    [InlineData("Other", "MerchentCode", "abc", false)]
    [InlineData(null, "MerchentCode", "abc", false)]
    public void The_gateway_needs_the_keys_of_its_own_provider(string name, string key, string value, bool ready)
    {
        var settings = new Dictionary<string, string> { [key] = value };
        if (name is not null) settings["PaymentGatewayName"] = name;
        Assert.Equal(ready, SitePaymentRules.IsGatewayReady(k => Setting(settings, k)));
    }

    [Theory]
    [InlineData(SitePaymentMode.NoPayment, false, 0, true)]
    [InlineData(SitePaymentMode.Gateway, false, 3, false)]
    [InlineData(SitePaymentMode.Gateway, true, 0, true)]
    [InlineData(SitePaymentMode.Receipt, true, 0, false)]
    [InlineData(SitePaymentMode.Receipt, false, 1, true)]
    [InlineData(SitePaymentMode.Both, true, 0, false)]
    [InlineData(SitePaymentMode.Both, false, 1, false)]
    [InlineData(SitePaymentMode.Both, true, 2, true)]
    [InlineData((SitePaymentMode)9, true, 2, false)]
    public void A_method_is_accepted_only_with_its_setup(SitePaymentMode mode, bool gateway, int accounts, bool ok)
        => Assert.Equal(ok, SitePaymentRules.Check(mode, gateway, accounts).Success);

    private static (IStudioUnitOfWork Uow, MemoryUow State) Studio(bool gateway, bool account)
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        if (gateway)
        {
            uow.Settings.Add(new Setting { Key = "PaymentGatewayName", Value = "Zarinpal" });
            uow.Settings.Add(new Setting { Key = "MerchentCode", Value = "m" });
        }
        if (account)
            uow.BankAccountProfiles.Add(new BankAccountProfile { ItemId = 5, OwnerName = "x", CardNumber = BankAccountTests.Card("603799189997123"), ShownOnSite = true });
        return (uow, state);
    }

    [Fact]
    public async Task The_server_refuses_a_method_the_studio_has_not_set_up_and_changes_nothing()
    {
        var (uow, _) = Studio(gateway: false, account: false);
        var handler = new SavePaymentModeCommandHandler(uow);

        foreach (var mode in new[] { SitePaymentMode.Gateway, SitePaymentMode.Receipt, SitePaymentMode.Both })
            Assert.Equal(ErrorType.Validation, (await handler.Handle(new SavePaymentModeCommand(mode), default)).ErrorType);
        Assert.Empty(uow.SiteProfiles);

        Assert.True((await handler.Handle(new SavePaymentModeCommand(SitePaymentMode.NoPayment), default)).Success);
    }

    [Fact]
    public async Task A_set_up_studio_can_choose_and_the_panel_is_told_what_is_unavailable()
    {
        var (uow, _) = Studio(gateway: true, account: false);
        var settings = await new GetSitePaymentSettingsQueryHandler(uow).Handle(new GetSitePaymentSettingsQuery(), default);
        Assert.True(settings.GatewayReady);
        Assert.Equal(SitePaymentRules.NoBankAccount, settings.ReceiptUnavailableReason);

        Assert.True((await new SavePaymentModeCommandHandler(uow).Handle(new SavePaymentModeCommand(SitePaymentMode.Gateway), default)).Success);
        Assert.Equal(SitePaymentMode.Gateway, uow.SiteProfiles.Single().PaymentMode);
        Assert.False((await new SavePaymentModeCommandHandler(uow).Handle(new SavePaymentModeCommand(SitePaymentMode.Both), default)).Success);
        Assert.Equal(SitePaymentMode.Gateway, uow.SiteProfiles.Single().PaymentMode);
    }
}
