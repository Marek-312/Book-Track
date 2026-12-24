namespace Friends;

using Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

[ApiController]
[Route("api/friends")]
[Tags("Friends")]
public class FriendsController:ControllerBase{
    private readonly FriendsService _service;

    public FriendsController(FriendsService service){
        _service=service;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetFriends()
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.GetFriendsAsync(userId);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpGet("requests")]
    public async Task<IActionResult> GetIncomingRequests()
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.GetIncomingRequestsAsync(userId);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("{friendUserId}/request")]
    public async Task<IActionResult> SendAFriendRequestAsync(string friendUserId)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.SendAFriendRequestAsync(userId,friendUserId);
        return ToActionResult(result,"Friend request could not be sent.");
    }

    [Authorize]
    [HttpPost("{friendUserId}/refuse")]
    public async Task<IActionResult> RefuseFriendRequestAsync(string friendUserId)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.RefuseFriendRequestAsync(userId,friendUserId);
        return ToActionResult(result,"Friend request could not be refused.");
    }

    [Authorize]
    [HttpPost("{friendUserId}/accept")]
    public async Task<IActionResult> AcceptFriendRequestAsync(string friendUserId)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.AcceptFriendRequestAsync(userId,friendUserId);
        return ToActionResult(result,"Friend request could not be accepted.");
    }

    [Authorize]
    [HttpPost("{friendUserId}/unfollow")]
    public async Task<IActionResult> UnfolowAFriendAsync(string friendUserId)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.UnfolowAFriendAsync(userId,friendUserId);
        return ToActionResult(result,"Friend could not be unfollowed.");
    }

    private string? GetUserId()
    {
        var userId=User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub");
        return string.IsNullOrWhiteSpace(userId)?null:userId;
    }

    private IActionResult ToActionResult(bool success,string failureMessage)
    {
        if(!success){
            return BadRequest(failureMessage);
        }
        return Ok(true);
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
