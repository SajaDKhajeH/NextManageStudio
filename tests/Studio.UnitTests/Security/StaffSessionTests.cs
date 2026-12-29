using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Api.Helpers;
using Studio.Api.Middlewares;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.CustomerSessions;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Queries.ValidateSession;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Studio.UnitTests.Security;

/// <summary>
/// AUTH 1: refresh rotation, expiry, role choice and the switch. The SQL behind the store is tested in
/// <c>Integration/UserSessionStoreIntegrationTests</c>.
/// </summary>
public class StaffSessionTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
        public void Advance(TimeSpan by) => Now += by;
    }

    private sealed class Audit : ILoginAuditLogger
    {
        public List<LoginOutcomes> Outcomes { get; } = [];

        public List<SecurityAuditEntry> Events { get; } = [];

        public Task LogEventAsync(SecurityAuditEntry entry)
        {
            Events.Add(entry);
            return Task.CompletedTask;
        }

        public Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default)
        {
            Outcomes.Add(entry.Outcome);
            return Task.CompletedTask;
        }
    }

    private static LoginUserRoleDto Role(long userRoleId, Roles role) =>
        new() { Id = (byte)role, UserRoleId = userRoleId, Name = role.ToString() };

    private sealed class World
    {
        public Clock Clock { get; } = new();
        public Audit Audit { get; } = new();
        public FakeSessionStore Store { get; } = new()
        {
            User = new SessionUser(10, "staff", "Staff Member", [Role(1, Roles.Admin), Role(2, Roles.Designer)])
        };
        public StaffSessionIssuer Issuer { get; }
        public IOptionsMonitor<AuthSessionOptions> Options { get; } =
            new SessionDoubles.Monitor<AuthSessionOptions>(new AuthSessionOptions { Enabled = true });

        public World(bool enabled = true)
            => Issuer = SessionDoubles.Issuer(enabled, Store, time: Clock);

        public StaffTokenDto SignIn(bool remember = false)
            => Issuer.Start(new LoginUserDto { Id = 10 }, Store.User!.Roles[0], remember);

        public Task<Studio.Application.Common.Result<StaffTokenDto>> Refresh(string token)
            => new RefreshSessionCommandHandler(Store, Issuer, Options, Clock,
                    NullLogger<RefreshSessionCommandHandler>.Instance, Audit)
                .Handle(new RefreshSessionCommand(token), default);
    }

    [Fact]
    public async Task A_refresh_rotates_the_token_and_the_parallel_tab_gets_only_an_access_token()
    {
        var world = new World();
        var first = world.SignIn().RefreshToken;

        var rotated = await world.Refresh(first);
        world.Clock.Advance(TimeSpan.FromSeconds(29));
        var parallel = await world.Refresh(first);

        Assert.True(rotated.Success);
        Assert.NotEqual(first, rotated.Data.RefreshToken);
        Assert.True(parallel.Success);
        Assert.Null(parallel.Data.RefreshToken);
        Assert.True((await world.Refresh(rotated.Data.RefreshToken)).Success);
    }

    [Theory]
    [InlineData(1, 31)] // the previous token after the grace time
    [InlineData(2, 0)]  // an older one, at once
    public async Task Using_a_replaced_token_again_ends_the_session(int rotations, int secondsLater)
    {
        var world = new World();
        var first = world.SignIn().RefreshToken;
        var current = first;
        for (var i = 0; i < rotations; i++)
            current = (await world.Refresh(current)).Data.RefreshToken;
        world.Clock.Advance(TimeSpan.FromSeconds(secondsLater));

        Assert.False((await world.Refresh(first)).Success);
        Assert.Equal(SessionRevokeReasons.TokenReuse, world.Store.Sessions.Single().RevokeReason);
        Assert.Equal(Studio.Domain.Enums.SecurityEvents.RefreshTokenReused, Assert.Single(world.Audit.Events).Event);
        Assert.False((await world.Refresh(current)).Success);
    }

    [Fact]
    public async Task Losing_the_rotation_race_is_answered_like_a_parallel_tab()
    {
        var world = new World();
        var first = world.SignIn().RefreshToken;
        world.Store.BeforeRotate = session =>
            (session.PreviousTokenHash, session.RefreshTokenHash) = (session.RefreshTokenHash, SessionSecrets.Hash("other tab"));

        var result = await world.Refresh(first);

        Assert.True(result.Success);
        Assert.Null(result.Data.RefreshToken);
        Assert.Null(world.Store.Sessions.Single().RevokedUtc);
    }

    [Fact]
    public async Task Eight_idle_hours_end_the_session_and_each_refresh_restarts_them()
    {
        var world = new World();
        var token = world.SignIn(remember: true).RefreshToken;

        world.Clock.Advance(TimeSpan.FromHours(7));
        token = (await world.Refresh(token)).Data.RefreshToken;
        world.Clock.Advance(TimeSpan.FromHours(7));
        token = (await world.Refresh(token)).Data.RefreshToken;
        world.Clock.Advance(TimeSpan.FromHours(8));

        Assert.False((await world.Refresh(token)).Success);
    }

    [Theory]
    [InlineData(false, 12)]
    [InlineData(true, 7 * 24)]
    public async Task No_activity_extends_a_session_past_its_end(bool remember, int hours)
    {
        var world = new World();
        var signedIn = world.SignIn(remember);
        Assert.Equal(hours * 3600, signedIn.RefreshExpiresInSeconds);

        var token = signedIn.RefreshToken;
        for (var passed = 6; passed < hours; passed += 6)
        {
            world.Clock.Advance(TimeSpan.FromHours(6));
            token = (await world.Refresh(token)).Data.RefreshToken;
        }
        world.Clock.Advance(TimeSpan.FromHours(6));

        Assert.False((await world.Refresh(token)).Success);
    }

    [Fact]
    public async Task A_removed_role_or_the_switch_turned_off_refuses_the_refresh()
    {
        var world = new World();
        var token = world.SignIn().RefreshToken;
        world.Store.User = world.Store.User! with { Roles = [Role(2, Roles.Designer)] };
        Assert.False((await world.Refresh(token)).Success);

        var off = new World(enabled: false);
        Assert.False((await off.Refresh(off.SignIn().RefreshToken)).Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nonsense")]
    [InlineData("a.b")]
    public async Task An_unknown_token_is_refused_and_revokes_nothing(string token)
    {
        var world = new World();
        world.SignIn();

        Assert.False((await world.Refresh(token)).Success);
        Assert.Null(world.Store.Sessions.Single().RevokedUtc);
    }

    [Fact]
    public async Task A_role_without_a_login_is_neither_chosen_nor_refreshed_when_another_role_has_one()
    {
        var world = new World();
        world.Store.User = world.Store.User! with { Roles = [Role(1, Roles.Admin), Role(2, Roles.Crane)] };
        var ticket = world.Issuer.CreateTicket(10, rememberMe: false);
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var choose = new SelectRoleCommandHandler(uow, world.Store, world.Issuer, world.Audit, world.Clock);

        Assert.Equal(Studio.Application.Common.ErrorType.Validation, (await choose.Handle(new(ticket, nameof(Roles.Crane)), default)).ErrorType);
        Assert.True((await choose.Handle(new(ticket, nameof(Roles.Admin)), default)).Success);

        // A session opened in such a role before this rule ends at its next refresh.
        var session = world.Issuer.Start(new LoginUserDto { Id = 10, UserName = "staff" }, Role(2, Roles.Crane), false);
        Assert.False((await world.Refresh(session.RefreshToken)).Success);
    }

    [Fact]
    public async Task Sign_out_ends_the_session()
    {
        var world = new World();
        var token = world.SignIn().RefreshToken;

        await new LogoutCommandHandler(world.Store, world.Clock).Handle(new LogoutCommand(token), default);

        Assert.False((await world.Refresh(token)).Success);
    }

    [Fact]
    public async Task A_login_ticket_issues_one_session_once()
    {
        var world = new World();
        var audit = new Audit();
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var handler = new SelectRoleCommandHandler(uow, world.Store, world.Issuer, audit, world.Clock);
        var ticket = world.Issuer.CreateTicket(10, rememberMe: true);

        var wrongRole = await handler.Handle(new SelectRoleCommand(ticket, "Editor"), default);
        var chosen = await handler.Handle(new SelectRoleCommand(ticket, "Designer"), default);
        var again = await handler.Handle(new SelectRoleCommand(ticket, "Designer"), default);

        Assert.False(wrongRole.Success);
        Assert.True(chosen.Success);
        Assert.NotNull(chosen.Data.RefreshToken);
        Assert.Equal(2, world.Store.Sessions.Single().UserRoleId);
        Assert.False(again.Success);
        Assert.Equal([LoginOutcomes.Succeeded], audit.Outcomes);
    }

    [Fact]
    public async Task An_expired_ticket_is_refused()
    {
        var world = new World();
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var ticket = world.Issuer.CreateTicket(10, false);
        world.Clock.Advance(TimeSpan.FromMinutes(6));

        var result = await new SelectRoleCommandHandler(uow, world.Store, world.Issuer, new Audit(), world.Clock)
            .Handle(new SelectRoleCommand(ticket, "Admin"), default);

        Assert.False(result.Success);
        Assert.Empty(world.Store.Sessions);
    }

    // ---------- tokens and the request pipeline ----------

    private sealed class CurrentTenant : ICurrentTenantService
    {
        TenantContext ICurrentTenantService.CurrentTenant => new() { TenantId = 1 };
    }

    [Fact]
    public void A_session_token_names_its_session_and_the_old_token_does_not()
    {
        var clock = new Clock { Now = DateTimeOffset.UtcNow };
        var jwt = new JwtTokenHelper(Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Secret = new string('k', 32), Issuer = "i", Audience = "a", ExpiryMinutes = 1_440
        }), clock, new CurrentTenant());
        var user = new LoginUserDto { Id = 10, UserName = "staff" };
        var sid = Guid.NewGuid();
        var handler = new JwtSecurityTokenHandler();

        var session = handler.ReadJwtToken(jwt.IssueSessionToken(user, Role(1, Roles.Admin), sid,
            clock.Now.UtcDateTime.AddMinutes(15)));
        var legacy = handler.ReadJwtToken(jwt.IssueToken(user, Role(1, Roles.Admin)));

        Assert.Equal(sid.ToString("N"), session.Claims.Single(x => x.Type == StudioClaimTypes.SessionId).Value);
        Assert.Equal(15, Math.Round((session.ValidTo - clock.Now.UtcDateTime).TotalMinutes));
        Assert.DoesNotContain(legacy.Claims, x => x.Type == StudioClaimTypes.SessionId);
        Assert.Equal(1_440, Math.Round((legacy.ValidTo - clock.Now.UtcDateTime).TotalMinutes));
    }

    private sealed class Sender(bool valid) : MediatR.ISender
    {
        public ValidateUserSessionQuery? Asked { get; private set; }
        public ValidateCustomerSessionQuery? AskedCustomer { get; private set; }

        public Task<TResponse> Send<TResponse>(MediatR.IRequest<TResponse> request, CancellationToken ct = default)
        {
            if (request is ValidateCustomerSessionQuery customer)
                AskedCustomer = customer;
            else
                Asked = (ValidateUserSessionQuery)(object)request;
            return Task.FromResult((TResponse)(object)valid);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : MediatR.IRequest
            => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(MediatR.IStreamRequest<TResponse> request,
            CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default)
            => throw new NotSupportedException();
    }

    private sealed class Problems : IProblemDetailsService
    {
        public ValueTask WriteAsync(ProblemDetailsContext context) => ValueTask.CompletedTask;
    }

    [Theory]
    [InlineData(true, "1", null, false)]                                    // staff token from before the switch
    [InlineData(false, "1", null, true)]
    [InlineData(true, "1", "0f8fad5bd9cb469fa16570867728950e", true)]
    [InlineData(false, "1", "0f8fad5bd9cb469fa16570867728950e", true)]     // still checked when switched off
    [InlineData(true, "0", null, false)]                                    // customer token from before sessions
    [InlineData(false, "0", null, false)]                                   // the staff switch does not matter to it
    [InlineData(false, "0", "0f8fad5bd9cb469fa16570867728950e", true)]
    [InlineData(true, "-1", null, true)]                                    // platform account
    public async Task The_pipeline_wants_a_session_from_staff_only_while_switched_on(
        bool enabled, string userRoleId, string? sid, bool passes)
    {
        var claims = new List<Claim>
        {
            new(StudioClaimTypes.UserId, "10"),
            new(StudioClaimTypes.UserRoleId, userRoleId),
            new(ClaimTypes.Role, userRoleId == "0" ? "Customer" : userRoleId == "-1" ? "SystemAdmin" : "Admin"),
            new(JwtRegisteredClaimNames.NameId, "owner")
        };
        if (sid != null)
            claims.Add(new Claim(StudioClaimTypes.SessionId, sid));
        var services = new ServiceCollection()
            .AddSingleton<IOptionsMonitor<AuthSessionOptions>>(
                new SessionDoubles.Monitor<AuthSessionOptions>(new AuthSessionOptions { Enabled = enabled }))
            .AddSingleton<IOptionsMonitor<PlatformOptions>>(new SessionDoubles.Monitor<PlatformOptions>(
                new PlatformOptions { Admins = { new() { UserName = "owner" } } }))
            .BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
        };
        var passed = false;
        var sender = new Sender(valid: true);
        var middleware = new UserValidationMiddleware(_ =>
        {
            passed = true;
            return Task.CompletedTask;
        }, NullLogger<UserValidationMiddleware>.Instance);

        await middleware.InvokeAsync(context, sender, new CurrentTenant(), new Problems());

        Assert.Equal(passes, passed);
        if (passes && sid != null)
            Assert.Equal(Guid.Parse(sid), userRoleId == "0" ? sender.AskedCustomer!.Sid : sender.Asked!.Sid);
    }
}
