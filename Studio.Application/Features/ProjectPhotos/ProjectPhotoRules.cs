using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.ProjectPhotos;

/// <summary>What may be uploaded. Originals are kept out by the longest side as well as by the size.</summary>
public static class ProjectPhotoRules
{
    public const int MaxSide = 2560, MaxThumbSide = 640, MaxThumbBytes = 150 * 1024;
    /// <summary>Highest limit a platform admin may give one photo.</summary>
    public const int MaxPhotoBytesLimit = 5 * 1024 * 1024;

    public const string NotJpeg = "فقط عکس JPG پذیرفته می‌شود";
    public const string TooManyPixels = "ابعاد عکس بیشتر از حد نسخه سبک است";

    public static string TooLarge(int maxBytes) => $"حجم عکس بیشتر از سقف {maxBytes / 1024:#,0} کیلوبایت است";

    /// <summary>The code of a photo: its file name without folder and extension.</summary>
    public static string CodeOf(string fileName)
    {
        var name = (fileName ?? "").Split('/', '\\')[^1];
        var dot = name.LastIndexOf('.');
        if (dot > 0)
            name = name[..dot];
        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return name.Length > ProjectPhotoFile.CodeMaxLength ? name[..ProjectPhotoFile.CodeMaxLength].Trim() : name;
    }

    public static Result Check(byte[] photo, byte[] thumb, int maxPhotoBytes, out (int Width, int Height) size)
    {
        size = default;
        if (photo is null || photo.Length == 0 || thumb is null || thumb.Length == 0)
            return Result.Invalid("فایل عکس خالی است");
        if (photo.Length > maxPhotoBytes)
            return Result.Invalid(TooLarge(maxPhotoBytes));
        if (JpegSize(photo) is not { } full || JpegSize(thumb) is not { } small)
            return Result.Invalid(NotJpeg);
        if (Math.Max(full.Width, full.Height) > MaxSide || Math.Max(small.Width, small.Height) > MaxThumbSide || thumb.Length > MaxThumbBytes)
            return Result.Invalid(TooManyPixels);
        size = full;
        return Result.Ok();
    }

    /// <summary>Width and height from the frame header; <c>null</c> when the content is not a JPEG.</summary>
    public static (int Width, int Height)? JpegSize(byte[] data)
    {
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
            return null;
        var i = 2;
        while (i + 9 < data.Length)
        {
            if (data[i] != 0xFF)
                return null;
            var marker = data[i + 1];
            if (marker == 0xFF) // fill byte
            {
                i++;
                continue;
            }
            // SOF0..SOF15 without DHT (C4), JPG (C8) and DAC (CC).
            if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
            {
                var (height, width) = ((data[i + 5] << 8) | data[i + 6], (data[i + 7] << 8) | data[i + 8]);
                return width > 0 && height > 0 ? (width, height) : null;
            }
            if (marker is 0xD9 or 0xDA) // image data before any frame header
                return null;
            var length = (data[i + 2] << 8) | data[i + 3];
            if (length < 2)
                return null;
            i += 2 + length;
        }
        return null;
    }

    public static string PathOf(ProjectPhotoFile photo, bool thumb) => PathOf(photo.ProjectId, photo.Key, thumb);

    public static string PathOf(long projectId, Guid key, bool thumb) => $"{projectId}/{key:N}{(thumb ? "_t" : "")}.jpg";

    /// <summary>Changes when the photo is replaced, so an answer to the old version is not taken for the new one.</summary>
    public static long VersionOf(ProjectPhotoFile photo)
        => new DateTimeOffset(DateTime.SpecifyKind(photo.UploadedAtUtc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
}
