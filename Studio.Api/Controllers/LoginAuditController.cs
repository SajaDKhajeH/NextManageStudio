using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

/// <summary>
/// Sign-in audit reports (staff password logins and customer OTP logins of the current tenant). Read-only: the log is
/// written by the sign-in handlers and can never be changed through the API. Admin and Secretary only.
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class LoginAuditController : BaseController
{
    /// <summary>Paged, filterable sign-in log, newest first (GET /LoginAudit/Logs).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<PaginatedResultDto<LoginAuditLogDto>>>> Logs([FromQuery] GetLoginAuditLogsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Totals, outcome/method split, daily series and top failing sources for a period (GET /LoginAudit/Summary).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<LoginAuditSummaryDto>>> Summary([FromQuery] GetLoginAuditSummaryQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
