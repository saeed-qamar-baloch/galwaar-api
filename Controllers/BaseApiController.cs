using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using RekhtaBalochi.DTOs.Common;

namespace RekhtaBalochi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected string? CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);

    protected bool IsAuthenticated => User.Identity?.IsAuthenticated ?? false;

    protected IActionResult OkResponse<T>(T data, string? message = null) =>
        Ok(ApiResponse<T>.Ok(data, message));

    protected IActionResult CreatedResponse<T>(string routeName, object routeValues, T data, string? message = null) =>
        CreatedAtRoute(routeName, routeValues, ApiResponse<T>.Ok(data, message));

    protected IActionResult FailResponse(string message, int statusCode = 400) =>
        StatusCode(statusCode, ApiResponse<object>.Fail(message));
}
