using System.Net;

namespace LibraryManagement.Application.Common.Results;

public class ServiceResult<T>
{
    public bool Success { get; init; }
    public HttpStatusCode StatusCode { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, string message = "Success")
        => new()
        {
            Success = true,
            StatusCode = HttpStatusCode.OK,
            Data = data,
            Message = message
        };

    public static ServiceResult<T> Created(T data, string message = "Created successfully")
        => new()
        {
            Success = true,
            StatusCode = HttpStatusCode.Created,
            Data = data,
            Message = message
        };

    public static ServiceResult<T> NoContent(string message = "No content")
        => new()
        {
            Success = true,
            StatusCode = HttpStatusCode.NoContent,
            Message = message
        };

    public static ServiceResult<T> BadRequest(string message)
        => new()
        {
            Success = false,
            StatusCode = HttpStatusCode.BadRequest,
            Message = message
        };

    public static ServiceResult<T> Unauthorized(string message = "Unauthorized")
        => new()
        {
            Success = false,
            StatusCode = HttpStatusCode.Unauthorized,
            Message = message
        };

    public static ServiceResult<T> Forbidden(string message = "Forbidden")
        => new()
        {
            Success = false,
            StatusCode = HttpStatusCode.Forbidden,
            Message = message
        };

    public static ServiceResult<T> NotFound(string message = "Not found")
        => new()
        {
            Success = false,
            StatusCode = HttpStatusCode.NotFound,
            Message = message
        };

    public static ServiceResult<T> Conflict(string message)
        => new()
        {
            Success = false,
            StatusCode = HttpStatusCode.Conflict,
            Message = message
        };

    public static ServiceResult<T> Failure(string message = "Internal server error")
        => new()
        {
            Success = false,
            StatusCode = HttpStatusCode.InternalServerError,
            Message = message
        };
}
