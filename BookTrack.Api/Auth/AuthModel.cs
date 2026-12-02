namespace Auth;

using System.ComponentModel.DataAnnotations;

public class UserRegisterDto
{
    [Required]
    public required string username { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid email addres")]
    public required string email { get; set; }
    [Required]
    public required string password { get; set; }
}
public class UserLoginDTO
{
    [Required]
    public required string usernameOrEmail { get; set; }

    [Required]
    public required string password { get; set; }
}
