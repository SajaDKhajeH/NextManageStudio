using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

public record GetPersonnelProfileQuery(string Id) : IRequest<Result<PersonnelProfileHeaderDto>>;

public class GetPersonnelProfileSectionQuery : IRequest<Result<object>>
{
    public string Id { get; set; }
    public string Section { get; set; }
    public string RoleId { get; set; }
    public string Status { get; set; }
    public string Q { get; set; }
    public string From { get; set; }
    public string To { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetPersonnelProfileQueryHandler(
    ICurrentUserService currentUser, IPersonnelProfileAccess access, IAlertAccess alerts)
    : IRequestHandler<GetPersonnelProfileQuery, Result<PersonnelProfileHeaderDto>>
{
    public async Task<Result<PersonnelProfileHeaderDto>> Handle(GetPersonnelProfileQuery request, CancellationToken ct)
    {
        var resolved = await access.ResolveAsync(request.Id, ct);
        if (!resolved.Success)
            return resolved.Failed<PersonnelProfileHeaderDto>();

        var person = resolved.Data;
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, AlertTime.Tehran).Date;
        return Result<PersonnelProfileHeaderDto>.Ok(new PersonnelProfileHeaderDto
        {
            PersonnelId = person.Id,
            Name = person.Name,
            EmploymentStatus = person.Active ? "فعال" : "غیرفعال",
            Viewer = person.IsSelf ? "self" : "manager",
            Roles = person.Roles.Select(r => new PersonnelRole(r.Key, r.Title, r.Active)).ToList(),
            Sections = PersonnelProfileRules.AllowedSections(currentUser.Role, await alerts.GetViewerAsync(ct) != null),
            Calendar = new PersonnelCalendar(today.ToShamsi(), today.AddDays(1).ToShamsi(), today.AddDays(6).ToShamsi())
        });
    }
}
