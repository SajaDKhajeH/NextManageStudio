namespace Studio.Application.Common;

public class Result
{

    public bool Success { get; init; }
    public bool IsFailure
        => !Success;

    public string Message { get; init; }

    public Result()
      => Success = true;

    public Result(string message)
    {
        Success = false;
        Message = message;
    }

    public static Result Failure(string msg)
         => new(msg);

    public static Result Ok()
        => new();
}
public class Result<T> : Result
{
    public static Result<T> Ok(T data)
    {
        return new Result<T>()
        {
            Success = true,
            Data = data
        };
    }
    public T Data { get; init; }
    public static new Result<T> Failure(string msg)
    {
        return new Result<T>()
        {
            Success = false,
            Message = msg
        };
    }
}
public static class ResultExtentions
{
    public static Result<T> Failed<T>(this Result operationResult, T defaultValue = default)
    {
        return new Result<T>
        {
            Success = false,
            Message = operationResult.Message
        };
    }
}