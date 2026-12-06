using Studio.Application.Common.Abstractions;
using static Studio.Application.Common.Abstractions.ParentRecipientResolver;

namespace Studio.UnitTests.Common;

public class ParentRecipientResolverTests
{
    private static readonly Parent Father = new(51, "09121234567", true);
    private static readonly Parent Mother = new(52, "09121234568", true);

    [Fact]
    public void Both_enabled_sends_to_each_parent_with_a_valid_mobile()
        => Assert.Equal(new long[] { 51, 52 }, Ids(Resolve(true, true, Father, Mother)));

    [Fact]
    public void Both_enabled_skips_a_parent_without_a_valid_mobile()
        => Assert.Equal(new long[] { 52 }, Ids(Resolve(true, true, Father with { Mobile = null! }, Mother)));

    [Fact]
    public void Father_only_sends_only_to_father_when_reachable()
        => Assert.Equal(new long[] { 51 }, Ids(Resolve(true, false, Father, Mother)));

    [Fact]
    public void Mother_only_sends_only_to_mother_when_reachable()
        => Assert.Equal(new long[] { 52 }, Ids(Resolve(false, true, Father, Mother)));

    [Fact]
    public void Father_only_falls_back_to_mothers_mobile_when_father_has_none()
        => Assert.Equal(new long[] { 52 }, Ids(Resolve(true, false, Father with { Mobile = null! }, Mother)));

    [Fact]
    public void Mother_only_falls_back_to_fathers_mobile_when_mother_has_none()
        => Assert.Equal(new long[] { 51 }, Ids(Resolve(false, true, Father, Mother with { Mobile = "" })));

    [Fact]
    public void Father_only_without_any_fallback_resolves_to_nobody()
        => Assert.Empty(Resolve(true, false, Father with { Mobile = null! }, Mother with { Mobile = null! }));

    [Fact]
    public void Mother_only_without_any_fallback_resolves_to_nobody()
        => Assert.Empty(Resolve(false, true, Father with { Mobile = null! }, Mother with { Mobile = null! }));

    [Fact]
    public void Neither_parent_enabled_resolves_to_nobody()
        => Assert.Empty(Resolve(false, false, Father, Mother));

    [Fact]
    public void Cross_tenant_or_missing_person_is_never_texted()
    {
        Assert.Empty(Resolve(true, true, Father with { SameTenant = false }, Mother with { PersonId = null }));
        Assert.Empty(Resolve(true, false, Father with { SameTenant = false }, Mother with { SameTenant = false }));
    }

    private static long[] Ids(IReadOnlyList<Parent> parents) => [.. parents.Select(x => x.PersonId!.Value)];
}
