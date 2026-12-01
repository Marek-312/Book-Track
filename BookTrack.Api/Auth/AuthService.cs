namespace Auth;


using User;
using System;
using Microsoft.AspNetCore.Mvc;
using Response;
using System;
using System.Text;
using System.Security.Cryptography;

public class AuthService
{
    private readonly UserRepository repository;
    public AuthService(UserRepository repo)
    {
        repository = repo;
    }
    //helper funkcija koju sam nasao online
    private string ComputeHash(string input, HashAlgorithm algorithm)
    {
       Byte[] inputBytes = Encoding.UTF8.GetBytes(input);

       Byte[] hashedBytes = algorithm.ComputeHash(inputBytes);

       return BitConverter.ToString(hashedBytes);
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
        string passwordHash=ComputeHash(dto.password,new SHA256CryptoServiceProvider());
        var user =new User{
            id=Convert.ToString(g),
            username=dto.username,
            email=dto.email,
            password=passwordHash,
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
