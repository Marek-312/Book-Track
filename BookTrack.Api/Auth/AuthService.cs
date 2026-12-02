namespace Auth;


using User;
using System;
using Microsoft.AspNetCore.Mvc;
using Response;
using BCrypt.Net;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;


public class AuthService
{
    private readonly UserRepository repository;
    private readonly IConfiguration config;

    public AuthService(UserRepository repo)
    {
        repository = repo;
        this.config = config;
    }
    //helper funkcija koju sam nasao online
    private string GenerateJwt(string userId)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, userId) },
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    public async Task<Result<User>> RegisterUserAsync(UserRegisterDto dto)
    {
        try{
        bool result=await repository.CheckEmailAndUsername(dto.username,dto.email);
        if(!result){
            return Result<User>.Failiure(new Error("409","There is already a user with such email or username",ErrorType.Conflict));
        }
        //generating a id
        Guid g = Guid.NewGuid();
        //hashing a password
        //
        // //creating a user
        var user =new User{
            id=Convert.ToString(g),
            username=dto.username,
            email=dto.email,
            password=BCrypt.HashPassword(dto.password),
            joinedAt=DateTime.UtcNow.ToString(),
        };
        await repository.CreateUserAsync(user);
        return Result<User>.Succes(user);
        }
        catch(Exception e){

            return Result<User>.Failiure(new Error("500","Internal server error",ErrorType.Conflict));

        }
    }
    public async Task<Result<string>>LoginUserAsync(UserLoginDTO dto){
        var UserExists=await repository.CheckEmailAndUsername(dto.usernameOrEmail);
        if(!UserExists){
            return Result<string>.Failiure(new Error("401","Bad username or password",ErrorType.Validation));
        }
        //from this point on we know that the username or email is correct
        var passwordHash=BCrypt.HashPassword(dto.password);
        var correctLogin=await repository.CheckPasswordUser(dto.usernameOrEmail,passwordHash);
        if(correctLogin==null){
            return Result<string>.Failiure(new Error("401","Bad username or password",ErrorType.Validation));
        }

        return Result<string>.Succes(GenerateJwt(correctLogin));

    }
}
