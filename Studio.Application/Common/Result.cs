using System.Text.Json.Serialization;

namespace Studio.Application.Common;

public class Result
{
    private ErrorType _errorType;

    public bool Success { get; set; }
    public bool IsFailure
        => !Success;

    public string Message { get; set; }

    /// <summary>
    /// Failure classification. Always <see cref="ErrorType.None"/> on success and never
    /// <see cref="ErrorType.None"/> on failure (unclassified failures report <see cref="ErrorType.Failure"/>).
    /// Omitted from JSON on success.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ErrorType ErrorType
    {
        get => Success ? ErrorType.None : _errorType == ErrorType.None ? ErrorType.Failure : _errorType;
        set => _errorType = value;
    }

    /// <summary>
    /// Set on a failure that is a definitive rejection with no side effect (nothing was written or queued), so a client
    /// may start over safely. Omitted from JSON unless true; absent/false on an uncertain failure.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool NoSideEffects { get; set; }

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

    public static Result Failed(ErrorType errorType, string msg)
        => new(msg) { ErrorType = errorType };

    public static Result Invalid(string msg) => Failed(ErrorType.Validation, msg);
    public static Result NotFound(string msg) => Failed(ErrorType.NotFound, msg);
    public static Result Conflict(string msg) => Failed(ErrorType.Conflict, msg);
    public static Result Unauthorized(string msg) => Failed(ErrorType.Unauthorized, msg);
    public static Result Forbidden(string msg) => Failed(ErrorType.Forbidden, msg);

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
        => Failed(ErrorType.Failure, msg);

    public static new Result<T> Failed(ErrorType errorType, string msg)
    {
        return new Result<T>()
        {
            Success = false,
            Message = msg,
            ErrorType = errorType
        };
    }

    public static new Result<T> Invalid(string msg) => Failed(ErrorType.Validation, msg);
    public static new Result<T> NotFound(string msg) => Failed(ErrorType.NotFound, msg);
    public static new Result<T> Conflict(string msg) => Failed(ErrorType.Conflict, msg);
    public static new Result<T> Unauthorized(string msg) => Failed(ErrorType.Unauthorized, msg);
    public static new Result<T> Forbidden(string msg) => Failed(ErrorType.Forbidden, msg);
}

public static class ResultExtentions
{
    /// <summary>Re-types a failed result, preserving its message and <see cref="ErrorType"/>.</summary>
    public static Result<T> Failed<T>(this Result operationResult, T defaultValue = default)
    {
        return new Result<T>
        {
            Success = false,
            Message = operationResult.Message,
            ErrorType = operationResult.ErrorType,
            NoSideEffects = operationResult.NoSideEffects
        };
    }
}
