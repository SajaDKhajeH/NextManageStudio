using Studio.Application.Features.ProjectPhotos;

namespace Studio.UnitTests.ProjectPhotos;

public class ProjectPhotoRulesTests
{
    /// <summary>A JPEG header of the given size, followed by filling.</summary>
    internal static byte[] Jpeg(int width, int height, int bytes = 1000)
    {
        var data = new byte[Math.Max(bytes, 40)];
        byte[] head =
        [
            0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 2, // an application segment first, as cameras and browsers write it
            0xFF, 0xC0, 0, 17, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 3
        ];
        head.CopyTo(data, 0);
        return data;
    }

    [Theory]
    [InlineData("0012.jpg", "0012")]
    [InlineData(@"C:\photos\IMG_4501.edited.JPEG", "IMG_4501.edited")]
    [InlineData("../../x/عکس ۱.jpg", "عکس ۱")]
    [InlineData(".jpg", ".jpg")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    public void The_code_is_the_file_name(string? name, string code) => Assert.Equal(code, ProjectPhotoRules.CodeOf(name!));

    [Fact]
    public void Only_light_jpegs_pass()
    {
        var thumb = Jpeg(400, 300);
        Assert.True(ProjectPhotoRules.Check(Jpeg(2048, 1365), thumb, 2000, out var size).Success);
        Assert.Equal((2048, 1365), size);

        string Refused(byte[] photo, byte[] small) => ProjectPhotoRules.Check(photo, small, 2000, out _).Message;
        Assert.Equal(ProjectPhotoRules.TooLarge(2000), Refused(Jpeg(2048, 1365, 2001), thumb));
        Assert.Equal(ProjectPhotoRules.TooManyPixels, Refused(Jpeg(6000, 4000), thumb)); // an original, however small the file
        Assert.Equal(ProjectPhotoRules.TooManyPixels, Refused(Jpeg(2048, 1365), Jpeg(2048, 1365)));
        Assert.Equal(ProjectPhotoRules.NotJpeg, Refused("<html>........................................"u8.ToArray(), thumb));
        Assert.Equal(ProjectPhotoRules.NotJpeg, Refused([0xFF, 0xD8, 0xFF, 0xDA, 0, 4, 1, 2, 0, 0, 0, 0, 0, 0], thumb));
        Assert.NotNull(Refused([], thumb));
    }

    [Fact]
    public void Each_studio_has_its_own_folder_and_the_password_is_never_printed()
    {
        StorageConnection At(int tenant, string folder) => new(tenant, "ftp.host.ir", 21, "u", "top-secret", folder, true);
        Assert.Equal("/studio-7", At(7, "").Root);
        Assert.Equal("/private/photos/studio-8", At(8, "private/photos").Root);
        Assert.DoesNotContain("top-secret", At(7, "").ToString());
        Assert.DoesNotContain("top-secret", Save(password: "top-secret").ToString());
    }

    private static SaveTenantStorageCommand Save(string host = "ftp.host.ir", string folder = "", string? password = "p", int quota = 100, int photo = 1024)
        => new(1, host, 21, "user", password!, folder, true, quota, photo, false);

    [Fact]
    public void Host_folder_and_limits_are_checked()
    {
        var validator = new SaveTenantStorageCommandValidator();
        bool Valid(SaveTenantStorageCommand command) => validator.Validate(command).IsValid;

        Assert.True(Valid(Save()));
        Assert.True(Valid(Save(host: "10.0.0.5", folder: "/private/photos.v2/")));
        Assert.True(Valid(Save(password: null))); // keeps the stored one
        foreach (var host in new[] { "", "ftp://host.ir", "host.ir/x", "host ir", "-host" })
            Assert.False(Valid(Save(host: host)), host);
        foreach (var folder in new[] { "../other", "a/../b", "a//b", "a b", "پوشه", ".." })
            Assert.False(Valid(Save(folder: folder)), folder);
        Assert.False(Valid(Save(quota: 0)));
        Assert.False(Valid(Save(photo: 6000)));
    }
}
