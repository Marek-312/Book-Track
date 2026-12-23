namespace Recomendations;

using Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

[ApiController]
[Route("api/recomendations")]
[Tags("Recomendations")]
public class RecomendationsController:ControllerBase{
    private readonly RecomendationsService _service;

    public RecomendationsController(RecomendationsService service){
        _service=service;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> BooksThatMyFriendsAreLookingTopN([FromQuery] int n = 10)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.booksThatMyFriendsAreLookingtopN(userId,n);
        return ToActionResult(result);
    }

    private string? GetUserId()
    {
        var userId=User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub");
        return string.IsNullOrWhiteSpace(userId)?null:userId;
    }

    private IActionResult ToActionResult<T>(Result<T> result)
    {
        if(result.IsSucces){
            return Ok(result);
        }
        var error=result.Error!;
        return error.type switch{
            ErrorType.Validation=>BadRequest(error.Message),
            ErrorType.NotFound=>NotFound(error.Message),
            ErrorType.Conflict=>Conflict(error.Message),
            ErrorType.Unauthorized=>Unauthorized(error.Message),
            _=>StatusCode(500,error.Message)
        };
    }
}
