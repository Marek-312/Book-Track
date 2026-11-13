namespace Auth;


using User;
using System;
using Microsoft.AspNetCore.Mvc;
using Response;
using Microsoft.VisualBasic;

public class AuthService
{
    private readonly UserRepository repository;
    public AuthService(UserRepository repo)
    {
        repository = repo;
    }
    public async Task<Result<User>> RegisterUserAsync(UserRegisterDto dto)
    {
        //checking whether the user exists
        var existingUser = await this.repository.EmailExistsAsync(dto.email);
        if (existingUser)
        {
            return Result<User>.Failiure(new Error("409", "There is already a user with the same email", ErrorType.Conflict));
        }
        //sada ga proveravamo  u neo4j
        var existingUserId = await this.repository.GetUserIdByEmail(dto.email);

        var existingUserNeo = await this.repository.FindUserAsync(existingUserId!);
        if (existingUserNeo != null)
        {
            return Result<User>.Failiure(new Error("409", "There is already a user with the same email", ErrorType.Conflict));
        }
        //proveri da li user name postoji za ovo n
        string existingUsername = await this.repository.GetUsernameASync(dto.username);
        if (existingUsername != null)
        {
            return Result<User>.Failiure(new Error("409", "There is already a user with the same email", ErrorType.Conflict));
        }
    }
}