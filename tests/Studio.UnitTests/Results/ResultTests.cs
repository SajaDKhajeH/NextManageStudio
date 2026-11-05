using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Studio.Api.Extentions;
using Studio.Api.Filter;
using Studio.Api.Options;
using Studio.Application.Common;
using System.Text.Json;

namespace Studio.UnitTests.Results;

public class ResultTests
{
    [Fact]
    public void Success_has_no_error_type()
    {
        Assert.Equal(ErrorType.None, Result.Ok().ErrorType);
        Assert.Equal(ErrorType.None, new Result<int> { Success = true, ErrorType = ErrorType.Conflict }.ErrorType);
    }

    [Fact]
    public void Unclassified_failures_report_Failure()
    {
        Assert.Equal(ErrorType.Failure, Result.Failed("x").ErrorType);
        Assert.Equal(ErrorType.Failure, new Result<int> { Success = false, Message = "x" }.ErrorType);
        Assert.Equal(ErrorType.Failure, new Result("x").ErrorType);
    }

    [Fact]
    public void Typed_factories_set_error_type_and_retyping_preserves_it()
    {
        Assert.Equal(ErrorType.NotFound, Result<int>.NotFound("x").ErrorType);
        Assert.Equal(ErrorType.Forbidden, Result.Forbidden("x").ErrorType);
        Assert.Equal(ErrorType.Conflict, Result.Conflict("x").Failed<long>().ErrorType);
    }

    [Theory]
    [InlineData(ErrorType.None, 200)]
    [InlineData(ErrorType.Failure, 400)]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    public void Maps_error_type_to_status(ErrorType type, int status)
        => Assert.Equal(status, type.ToStatusCode());

    [Fact]
    public void Serializes_error_type_as_string_and_omits_it_on_success()
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Contains("\"errorType\":\"NotFound\"", JsonSerializer.Serialize(Result<int>.NotFound("x"), web));
        Assert.DoesNotContain("errorType", JsonSerializer.Serialize(Result<int>.Ok(1), web));
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, 404)]
    public void Filter_maps_status_only_when_enabled(bool enabled, int? expected)
    {
        var filter = new ResultHttpStatusFilter(Microsoft.Extensions.Options.Options.Create(
            new ApiResponseOptions { MapFailuresToHttpStatusCodes = enabled }));
        var objectResult = new ObjectResult(Result<int>.NotFound("missing"));
        var context = new ResultExecutingContext(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            [], objectResult, controller: new object());

        filter.OnResultExecuting(context);

        Assert.Equal(expected, objectResult.StatusCode);
    }

    [Fact]
    public void Filter_leaves_successful_results_alone()
    {
        var filter = new ResultHttpStatusFilter(Microsoft.Extensions.Options.Options.Create(
            new ApiResponseOptions { MapFailuresToHttpStatusCodes = true }));
        var objectResult = new ObjectResult(Result<int>.Ok(1));
        var context = new ResultExecutingContext(
            new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()),
            [], objectResult, controller: new object());

        filter.OnResultExecuting(context);

        Assert.Null(objectResult.StatusCode);
    }
}
