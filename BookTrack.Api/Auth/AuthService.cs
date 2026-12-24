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
    private readonly PasswordService passwordService;
    private readonly JwtService jwtService;
    public AuthService(UserRepository repo,PasswordService passwordHash,JwtService service)
    {
        repository = repo;
        this.config = config;
        passwordService=passwordHash;
        jwtService=service;

    }


    //helper funkcija koju sam nasao online

    public async Task<Result<User>> RegisterUserAsync(UserRegisterDto dto)
    {
        try{
        bool result=await repository.CheckEmailAndUsername(dto.email,dto.username);
        if(result){
            return Result<User>.Failiure(new Error("409","There is already a user with such email or username",ErrorType.Conflict));
        }
        //generating a id
        Guid g = Guid.NewGuid();
        string hashedPassword=passwordService.HashPassword(dto.password);

        // //creating a user
        var user =new User{
            id=Convert.ToString(g),
            username=dto.username,
            email=dto.email,
            password=hashedPassword,
            joinedAt=DateTime.UtcNow.ToString(),
        };

        var created=await repository.CreateUserAsync(user);
        if(!created){
            return Result<User>.Failiure(new Error("409","There is already a user with such email or username",ErrorType.Conflict));
        }
        return Result<User>.Succes(user);
        }
        catch(Exception e){

            return Result<User>.Failiure(new Error("500","Internal server error",ErrorType.Conflict));

        }
    }
    public async Task<Result<string>>LoginUserAsync(UserLoginDTO dto){
        //first we get user id

        var userId=await  repository.GetUserIdByIdentifierAsync(dto.usernameOrEmail);
        //if there is no such user we throw error

        if(userId==null){
            return Result<string>.Failiure(new Error("401","Wrong username or Password",ErrorType.Unauthorized));
        }
        //now we check his password but first we must retrive it from the database

        var userPassword=await repository.GetUserPasswordHash(userId);

        if(userPassword==null){
            return Result<string>.Failiure(new Error("409","Wrong username or Password",ErrorType.Conflict));
        }
        //from this point we have a passsword
        // now we should check it with our password AuthService
        if(!this.passwordService.VerifyPassword(userPassword,dto.password)){

            return Result<string>.Failiure(new Error("401","Wrong username or Password",ErrorType.Unauthorized));

        }

        return Result<string>.Succes(jwtService.GenerateToken(userId,dto.usernameOrEmail,"User"));

    }

    public async Task<Result<User?>>GetUserByIdAsync(string id){
        var result =await repository.GetUserHash(id);

        if(result==null){
            return Result<User?>.Failiure(new Error("404","NoSuchUser",ErrorType.NotFound));
        }

        return Result<User?>.Succes(result);

    }

}
