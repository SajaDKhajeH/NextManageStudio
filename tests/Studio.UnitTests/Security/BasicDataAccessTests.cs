using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Studio.Api.Controllers;
using Studio.Api.Filter;
using Studio.Application.Features.Permissions.Queries.CanOpenPage;
using Studio.Domain.Enums;
using System.Reflection;

namespace Studio.UnitTests.Security;

/// <summary>
/// What «اطلاعات پایه» defines is changed only by someone who was granted that page. The lookups stay open to all staff,
/// because every form reads them.
/// </summary>
public class BasicDataAccessTests
{
    public static TheoryData<Type> Controllers => new()
    {
        typeof(BasicDataController), typeof(TagController), typeof(TagGroupController),
        typeof(ProjectStatusController), typeof(NotificationTemplateController)
    };

    // Putting an existing tag on a customer or project is everyday work, not a change to the definitions.
    private static readonly string[] OpenWrites =
        ["AssignToFamily", "AssignToProject", "UnassignFromFamily", "UnassignFromProject"];

    [Theory]
    [MemberData(nameof(Controllers))]
    public void Every_write_needs_the_page_and_no_read_does(Type controller)
    {
        var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any()).ToList();
        Assert.NotEmpty(actions);

        foreach (var action in actions)
        {
            var isRead = action.GetCustomAttribute<HttpGetAttribute>() is not null;
            var expected = !isRead && !OpenWrites.Contains(action.Name);
            var gate = action.GetCustomAttribute<RequirePageAttribute>();
            Assert.True(expected == (gate?.Page == Pages.BasicData), $"{controller.Name}.{action.Name}");
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_action_runs_only_with_the_grant(bool granted)
    {
        var mediator = new PageMediator(granted);
        var http = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton<IMediator>(mediator).BuildServiceProvider()
        };
        var context = new ActionExecutingContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()), [], new Dictionary<string, object?>(), new object());
        var ran = false;

        await new RequirePageAttribute(Pages.BasicData).OnActionExecutionAsync(context, () =>
        {
            ran = true;
            return Task.FromResult(new ActionExecutedContext(context, [], new object()));
        });

        Assert.Equal(granted, ran);
        Assert.Equal(Pages.BasicData, mediator.Asked);
        if (!granted)
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
    }

    private sealed class PageMediator(bool granted) : IMediator
    {
        public Pages? Asked { get; private set; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            Asked = Assert.IsType<CanOpenPageQuery>(request).Page;
            return Task.FromResult((TResponse)(object)granted);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Publish(object notification, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => throw new NotSupportedException();
    }
}
