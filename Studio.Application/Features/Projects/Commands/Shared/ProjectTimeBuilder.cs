using Studio.Domain.Dtos.Project;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.Shared;

public static class ProjectTimeBuilder
{
    /// <summary>
    /// تبدیل تایم‌های ورودی به موجودیت ProjectTime همراه با فرزندان (تیم اجرایی، تجهیزات، عکس، ویدیو، سند)
    /// </summary>
    /// <param name="projectId">Id of an existing project; <c>0</c> for a new project — the times must then be attached
    /// through <c>Project.ProjectTimes</c> so EF sets <c>ProjectId</c> by relationship fix-up. Child entities
    /// (staff, equipment, photos, videos, albums) are attached through the time's collections for the same reason.</param>
    /// <param name="tenantId">Tenant of the project (required; the tenant interceptor only validates/fills as a safety net).</param>
    /// <param name="times">تایم‌های ورودی</param>
    /// <param name="userRoles">لیست نقش‌های کاربران برای resolve ذینفعان (UserId,RoleId)->UserRoleId</param>
    public static List<ProjectTime> Build(
        long projectId,
        int tenantId,
        IEnumerable<ProjectTimeModel> times,
        IReadOnlyCollection<UserRole> userRoles,
        bool isToman)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tenantId);

        var result = new List<ProjectTime>();
        if (times == null)
            return result;

        foreach (var t in times)
        {
            var date = new PersianDate(t.Date);
            var pt = new ProjectTime
            {
                Id = t.Id ?? 0,
                TenantId = tenantId,
                ProjectId = projectId,
                Date = date.Date,
                Time = string.IsNullOrWhiteSpace(t.Time) ? null : TimeSpan.Parse(t.Time),
                Duration = t.Duration,
                LocationId = t.Location.Id,
                HallId = t.Hall.Id,
                AlbumActive = t.AlbumActive,
                Albums = new List<ProjectAlbum>(),
                EquipmentsActive = t.EquipmentsActive,
                Equipments = new List<ProjectEquipment>(),
                PhotosActive = t.PhotosActive,
                Photos = new List<ProjectPhoto>(),
                StaffsActive = t.StaffsActive,
                Staffs = new List<ProjectStaff>(),
                VideosActive = t.VideosActive,
                Videos = new List<ProjectVideo>(),
            };

            if (t.Equipments != null)
            {
                foreach (var e in t.Equipments)
                {
                    var eq = ProjectEquipment.Create(new CreateProjectEquipmentDto
                    (
                        Id: e.Id ?? 0,
                        TenantId: tenantId,
                        ProjectTimeId: t.Id ?? 0,
                        EquipmentId: e.Equipment.Id,
                        Cost: new IranianMoney(e.Cost, isToman),
                        Description: e.Desc
                    ));
                    pt.Equipments.Add(eq);
                }
            }

            if (t.Team != null)
            {
                foreach (var s in t.Team)
                {
                    var st = ProjectStaff.Create(new CreateProjectStaffDto
                    (
                        Id: s.Id ?? 0,
                        TenantId: tenantId,
                        ProjectTimeId: t.Id ?? 0,
                        StaffUserRoleId: userRoles.Single(x => x.UserId == s.Beneficiary.Id && x.RoleId == s.Role.Id).Id,
                        Fee: new IranianMoney(s.NoPay == true ? 0 : s.Fee ?? 0, isToman),
                        NoPay: s.NoPay == true
                    ));
                    pt.Staffs.Add(st);
                }
            }

            if (t.Photos != null)
            {
                foreach (var f in t.Photos)
                {
                    var ph = ProjectPhoto.Create(new CreateProjectPhotoDto
                    (
                         f.Id ?? 0,
                         tenantId,
                         t.Id ?? 0,
                         f.Designer?.Id,
                         f.SelectCount,
                         f.ThemeCount,
                         f.ShotCount,
                         f.DesignerDescription,
                         f.SheetUrl,
                         f.Codes,
                         NormalizeShamsiDate(f.DeliveryDate)
                    ));
                    pt.Photos.Add(ph);
                }
            }

            if (t.Videos != null)
            {
                foreach (var f in t.Videos)
                {
                    var vi = ProjectVideo.Create(new CreateProjectVideoDto
                    (
                        f.Id ?? 0,
                        tenantId,
                        t.Id ?? 0,
                        f.Title,
                        f.VideoDuration,
                        f.VideoLength,
                        f.Editor.Id,
                        f.ClipType?.Id,
                        f.Description,
                        NormalizeShamsiDate(f.DeliveryDate)
                    ));
                    pt.Videos.Add(vi);
                }
            }

            if (t.AlbumActive && t.Albums != null)
            {
                foreach (var album in t.Albums)
                {
                    var al = ProjectAlbum.Create(new CreateProjectAlbumDto
                    (
                        album.Id ?? 0,
                        tenantId,
                        t.Id ?? 0,
                        album.Designer?.Id,
                        album.Size?.Id,
                        album.Type?.Id,
                        album.SheetCount,
                        album.ExtraSheetCount,
                        album.DesignerDescription,
                        NormalizeShamsiDate(album.DeliveryDate)
                    ));
                    pt.Albums.Add(al);
                }
            }

            result.Add(pt);
        }

        return result;
    }

    /// <summary>
    /// نرمال‌سازی تاریخ شمسی اختیاری (تبدیل ارقام فارسی به انگلیسی)، مثل ۱۴۰۵/۰۴/۰۳ به 1405/04/03
    /// </summary>
    private static string NormalizeShamsiDate(string persianDate)
    {
        return string.IsNullOrWhiteSpace(persianDate)
            ? null
            : new PersianDate(persianDate).Date;
    }

    /// <summary>
    /// شناسه‌های کاربرانِ عضو تیم اجراییِ همه تایم‌ها، برای بارگذاری یکجای UserRole
    /// </summary>
    public static long[] CollectTeamUserIds(IEnumerable<ProjectTimeModel> times)
    {
        if (times == null)
            return Array.Empty<long>();

        return times
            .Where(t => t.Team != null)
            .SelectMany(t => t.Team)
            .Select(b => b.Beneficiary.Id)
            .Distinct()
            .ToArray();
    }
}