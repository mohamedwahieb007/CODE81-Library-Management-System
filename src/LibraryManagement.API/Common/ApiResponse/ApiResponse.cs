using LibraryManagement.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace LibraryManagement.API.Common.ApiResponse;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public HttpStatusCode StatusCode { get; set; }
}

public static class ApiResponse
{
    public static IActionResult FromResult<T>(ControllerBase controller, ServiceResult<T> result)
    {
        if (result is null)
        {
            return controller.StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiResponse<object>
                {
                    Success = false,
                    Message = "Unexpected null result",
                    StatusCode = HttpStatusCode.InternalServerError
                });
        }

        var response = new ApiResponse<T>
        {
            Success = result.Success,
            Message = result.Message,
            Data = result.Data,
            StatusCode = result.StatusCode
        };

        return controller.StatusCode((int)result.StatusCode, response);
    }
}
