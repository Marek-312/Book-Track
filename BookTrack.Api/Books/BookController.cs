namespace Books;
using Response;
using User;

using Microsoft.AspNetCore.Authentication.JwtBearer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;
using System.Text.Json;
[ApiController]
[Route("api/books")]
[Tags("Books")]
public class BookController:ControllerBase{
    private readonly BookService _service;

    public BookController(BookService service){
        _service=service;
    }

    [HttpGet("top-rated")]
    public async Task<IActionResult> FindTopNRatings([FromQuery] long n = 10)
    {
        var result=await _service.FindTopNRatings(n);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetBooks([FromQuery] string? q = null)
    {
        var result = await _service.GetBooksAsync(q);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyBooks()
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Unauthorized();
        }
        var result = await _service.GetMyBooksAsync(userId);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetBookById(string id)
    {
        var result = await _service.GetBookByIdAsync(id);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("create-book")]
    public async Task<IActionResult> SaveBookAsync([FromBody] BookCreateDTO book)
    {
        var result=await _service.SaveBookAsync(book);
        if(result.IsSucces){
            return StatusCode(201,result);
        }
        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("{bookId}/start-reading")]
    public async Task<IActionResult> StartReadingABook(string bookId)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.StartReadingABook(userId,bookId);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("{bookId}/want-to-read")]
    public async Task<IActionResult> WantsToRead(string bookId)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.WantsToRead(userId,bookId);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("{bookId}/finish-reading")]
    public async Task<IActionResult> HasReadABook(
        string bookId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JsonElement? body)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }

        double? rating=null;
        string? rateText=null;

        if(body.HasValue && body.Value.ValueKind!=JsonValueKind.Null){
            if(body.Value.ValueKind!=JsonValueKind.Object){
                return BadRequest("Request body must be a JSON object.");
            }

            if(body.Value.TryGetProperty("rating",out var ratingElement) &&
               ratingElement.ValueKind!=JsonValueKind.Null){
                if(ratingElement.ValueKind!=JsonValueKind.Number ||
                   !ratingElement.TryGetDouble(out var parsedRating)){
                    return BadRequest("Rating must be a number.");
                }
                rating=parsedRating;
            }

            if(body.Value.TryGetProperty("rateText",out var rateTextElement) &&
               rateTextElement.ValueKind!=JsonValueKind.Null){
                if(rateTextElement.ValueKind!=JsonValueKind.String){
                    return BadRequest("Review text must be a string.");
                }
                rateText=rateTextElement.GetString();
            }
        }

        var result=await _service.HasReadABook(userId,bookId,rating,rateText);
        return ToActionResult(result);
    }

    [Authorize]
    [HttpPost("{bookId}/rating")]
    public async Task<IActionResult> AddRating(string bookId,[FromBody] double rating)
    {
        var userId=GetUserId();
        if(userId==null){
            return Unauthorized();
        }
        var result=await _service.AddRating(userId,bookId,rating);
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
