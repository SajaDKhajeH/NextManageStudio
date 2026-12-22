using Studio.Application.Common;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Site;

public class SiteSubmissionRulesTests
{
    private const string Mobile = "09121234567";
    private static readonly DateOnly Today = new(2026, 12, 20);

    private static SitePersonInput Parent(string first = "علی", string last = "رضایی", string birth = "1370/05/10", string gender = "male", string mobile = "۰۹۱۲۱۲۳۴۵۶۷")
        => new(first, last, birth, gender, mobile);

    private static SiteChildInput Child(string first = "سارا", string last = "رضایی", string birth = "1404/01/15", string gender = "female")
        => new(first, last, birth, gender);

    private static Result<CleanPeople> Check(BookingPatternKind kind, SiteChildInput child, SitePersonInput parent)
        => SiteSubmissionRules.Check(kind, child, parent, Mobile, Today);

    [Fact]
    public void A_child_path_needs_a_child_and_a_parent_with_the_proven_mobile()
    {
        var ok = Check(BookingPatternKind.Child, Child(), Parent());
        Assert.True(ok.Success, ok.Message);
        Assert.Equal(Gender.Female, ok.Data.Child.Gender);
        Assert.Equal(Gender.Male, ok.Data.Parent.Gender);
        Assert.Equal(Mobile, ok.Data.Parent.Mobile);      // Persian digits accepted
        Assert.Equal("1404/01/15", ok.Data.Child.BirthDate);

        Assert.Equal(SiteSubmissionRules.ChildRequired, Check(BookingPatternKind.Child, null, Parent()).Message);
    }

    [Theory]
    [InlineData(BookingPatternKind.Family)]
    [InlineData(BookingPatternKind.Maternity)]
    [InlineData(BookingPatternKind.Portrait)]
    public void The_other_paths_are_one_person_and_refuse_a_child(BookingPatternKind kind)
    {
        Assert.True(Check(kind, null, Parent(gender: "female")).Success);
        Assert.Equal(SiteSubmissionRules.ChildNotAllowed, Check(kind, Child(), Parent()).Message);
        Assert.Equal(SiteSubmissionRules.ParentRequired, Check(kind, null, null).Message);
    }

    [Fact]
    public void Names_are_one_to_fifty_nine_characters_for_every_person()
    {
        var long59 = new string('ا', 59);
        Assert.True(Check(BookingPatternKind.Family, null, Parent(first: long59, last: long59)).Success);

        var tooLong = new string('ا', 60);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Family, null, Parent(first: tooLong)).Message);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Family, null, Parent(last: tooLong)).Message);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Child, Child(first: tooLong), Parent()).Message);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Child, Child(last: tooLong), Parent()).Message);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Family, null, Parent(first: "  ")).Message);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Family, null, Parent(first: "<img onerror=x>")).Message);
        Assert.Equal(SiteSubmissionRules.InvalidName, Check(BookingPatternKind.Family, null, Parent(first: "a\u0000b")).Message);
    }

    [Fact]
    public void Names_are_tidied_into_the_persian_letters_and_single_spaces()
        => Assert.Equal("علی ک", SiteSubmissionRules.CleanName("  علي   ك "));

    [Theory]
    [InlineData("")]
    [InlineData("not a date")]
    [InlineData("1405/13/40")]
    [InlineData("1406/01/01")]   // after "today" (1405/09/30)
    public void Birth_dates_must_be_real_and_not_in_the_future(string birth)
        => Assert.Equal(SiteSubmissionRules.InvalidBirthDate, Check(BookingPatternKind.Family, null, Parent(birth: birth)).Message);

    [Fact]
    public void A_gender_must_be_chosen_and_the_mobile_must_be_the_proven_one()
    {
        Assert.Equal(SiteSubmissionRules.InvalidGender, Check(BookingPatternKind.Family, null, Parent(gender: "")).Message);
        Assert.Equal(SiteSubmissionRules.InvalidGender, Check(BookingPatternKind.Child, Child(gender: "x"), Parent()).Message);
        Assert.Equal(SiteSubmissionRules.MobileMismatch, Check(BookingPatternKind.Family, null, Parent(mobile: "09129999999")).Message);
        Assert.Equal(SiteSubmissionRules.MobileMismatch, Check(BookingPatternKind.Family, null, Parent(mobile: "12")).Message);
    }

    [Fact]
    public void Receipts_are_checked_from_their_content()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0];
        byte[] jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0];
        byte[] pdf = "%PDF-1.7 ..."u8.ToArray();
        byte[] webp = "RIFF\0\0\0\0WEBPVP8 "u8.ToArray();

        Assert.Equal("image/png", SiteReceiptRules.Check(png).Data);
        Assert.Equal("image/jpeg", SiteReceiptRules.Check(jpg).Data);
        Assert.Equal("application/pdf", SiteReceiptRules.Check(pdf).Data);
        Assert.Equal("image/webp", SiteReceiptRules.Check(webp).Data);

        Assert.Equal(SiteReceiptRules.Empty, SiteReceiptRules.Check([]).Message);
        Assert.Equal(SiteReceiptRules.BadType, SiteReceiptRules.Check("<html><script>"u8.ToArray()).Message);
        Assert.Equal(SiteReceiptRules.BadType, SiteReceiptRules.Check("MZ\u0090\u0000 not a receipt"u8.ToArray()).Message); // an exe named .jpg
        var big = new byte[SiteReceiptRules.MaxBytes + 1];
        pdf.CopyTo(big, 0);
        Assert.Equal(SiteReceiptRules.TooLarge, SiteReceiptRules.Check(big).Message);
        Assert.True(SiteReceiptRules.Check(big[..SiteReceiptRules.MaxBytes]).Success);
    }
}
