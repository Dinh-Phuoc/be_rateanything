using Microsoft.AspNetCore.Mvc;
using Shared.Responses;

public static class BaseResponseExtensions
{
    public static ActionResult ToActionResult(this BaseResponse response)
        => new ObjectResult(response) { StatusCode = response.StatusCode };
}