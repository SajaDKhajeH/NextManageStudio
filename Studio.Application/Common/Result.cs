using System.Net.Http.Headers;

namespace Studio.Application.Common;

public class Result
{
    
    public bool IsSuccess { get; init; }
    public bool IsFailure
        => !IsSuccess;

    public string Message { get; init; }

    public Result()
      => IsSuccess = true;

    public Result(string message)
    {
        IsSuccess = false;
        Message = message;
    }

    public static Result Failure(string msg)
         => new(msg);

    public static Result Success()
        => new();
}
public class Result<T> : Result
{
    public static Result<T> Success(T data)
    {
        return new Result<T>()
        {
            IsSuccess = true,
            Data = data
        };
    }
    public T Data { get; init; }
}
public static class ResultExtentions
{
    public static Result<T> Failed<T>(this Result operationResult, T defaultValue = default)
    {
        return new Result<T>
        {
            IsSuccess = false,
            Message = operationResult.Message
        };
    }
}