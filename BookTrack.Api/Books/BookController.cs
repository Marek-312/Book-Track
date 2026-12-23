namespace Books;
using User;

using Microsoft.AspNetCore.Authentication.JwtBearer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
[ApiController]
[Route("[controller]")]
[Tags("Authentication")]
public class BookController:ControllerBase{
    private readonly BookService _service;
    public async SaveBookAsync(BookCreateDTO book){

    }
}
