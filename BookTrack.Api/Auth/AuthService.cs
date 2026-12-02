namespace Auth;


using User;
using System;
using Microsoft.AspNetCore.Mvc;
using Response;
using BCrypt.Net;
public class AuthService
{
    private readonly UserRepository repository;
    public AuthService(UserRepository repo)
    {
        repository = repo;
    }
    //helper funkcija koju sam nasao online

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
}
