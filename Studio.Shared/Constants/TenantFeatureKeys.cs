namespace Studio.Shared.Constants;

/// <summary>
/// Stable keys of the optional modules the platform switches on per tenant (stored in <c>TenantFeature</c>).
/// A new module: add its key here and its entry in <c>TenantFeatureCatalog</c>; never rename a released key.
/// </summary>
public static class TenantFeatureKeys
{
    public const string Survey = "survey";
    public const string Loyalty = "loyalty";
    public const string BookingWebsite = "booking-website";
    public const string StaffPay = "staff-pay";
    public const string PhotoUpload = "photo-upload";

    /// <summary>Activation of one staff role; <paramref name="roleName"/> is <c>Role.Name</c>.</summary>
    public static string ForRole(string roleName) => "role." + roleName.ToLowerInvariant();
}
