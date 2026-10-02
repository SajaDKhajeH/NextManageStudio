namespace Studio.Application.Common;

public class Result
{

    public bool Success { get; set; }
    public bool IsFailure
        => !Success;

    public string Message { get; set; }

    public Result()
      => Success = true;

    public Result(string message) : this(false, message)
    {
    }

    public Result(bool success, string message)
    {
        Success = success;
        Message = message;
    }

    public static Result Failed(string msg)
         => new(msg);

    public static Result Ok()
        => new();

    public static Result Ok(string msg)
        => new(true, msg);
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
    public T Data { get; set; }
    public static new Result<T> Failed(string msg)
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