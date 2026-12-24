namespace Auth;
using  Response;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
[ApiController]
[Route("[controller]")]
[Tags("Authentication")]
public class AuthController:ControllerBase{
    private readonly AuthService _service;

    public AuthController(AuthService service){
        _service=service;
    }
    [HttpPost("register")]
    public async Task<IActionResult>Register([FromBody]UserRegisterDto dto){
        var result=await _service.RegisterUserAsync(dto);
        if(result.IsSucces==false){
            return result.Error.type switch{
                ErrorType.Conflict => Conflict(result.Error.Message),
                ErrorType.Validation => BadRequest(result.Error.Message),
                _ => StatusCode(500, result.Error.type)
            };
        }
        return StatusCode(201, new
        {
              id = result.Value.id,
              username = result.Value.username,
              email = result.Value.email
        });
    }


    [HttpPost("login")]
    public async Task<IActionResult>Login([FromBody]UserLoginDTO dto){
        var result=await _service.LoginUserAsync(dto);
        if(result.IsSucces==false){
            return result.Error.type switch{
                ErrorType.Conflict => Conflict(result.Error.Message),
                ErrorType.Validation => BadRequest(result.Error.Message),
                ErrorType.NotFound=> NotFound(result.Error.Message),
                ErrorType.Unauthorized=>Unauthorized(result.Error.Message),
                _ => StatusCode(500, result.Error.Message)
            };
        }
        return StatusCode(201, new
        {
            jwtToken=result
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult>GetMyPersonalData(){
        var userId=User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(userId))
            return Unauthorized("Nemate pristup");

        Console.WriteLine($"userId iz tokena = '{userId}'");

        var user =await _service.GetUserByIdAsync(userId.ToString());
        if(user.IsSucces==false){
            return user.Error.type switch{
                ErrorType.Conflict => Conflict(user.Error.Message),
                ErrorType.Validation => BadRequest(user.Error.Message),
                ErrorType.NotFound=> NotFound(user.Error.Message),
                ErrorType.Unauthorized=>Unauthorized(user.Error.Message),
                _ => StatusCode(500, user.Error.Message)
            };
        }
        var currentUser = user.Value!;
        return Ok(Result<object>.Succes(new
        {
            id = currentUser.id,
            username = currentUser.username,
            email = currentUser.email,
            bio = currentUser.bio,
            avatarUrl = currentUser.avatarUrl,
            joinedAt = currentUser.joinedAt
        }));

    }

}
