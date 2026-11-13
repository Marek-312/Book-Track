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
        var existingUsername = await this.repository.GetUsernameASync(dto.username);
        if (existingUsername != null)
        {
            return Result<User>.Failiure(new Error("409", "There is already a user with the same email", ErrorType.Conflict));
        }
        //od ove tacke pa nadalje nema sanse  da user ne postoji i da mu je ispravna sifra\
        //first we generate uuid for user id
        Guid id = Guid.NewGuid();
        string userId = id.ToString();
        var newUser = new User
        {
            key = userId,
            email = dto.email,
            username = dto.email,

        };
        try
        {

            //theeeen we add user email to the email exist/get functions
            await this.repository.SaveEmail(dto.email, userId);
            await this.repository.SaveUsernameAsync(dto.username, userId);

            await this.repository.SaveUserHashAsync(newUser);
            await this.repository.SaveUserAsync(newUser);
            return Result<User>.Succes(newUser);
        }
        catch (Exception)
        {

            await this.repository.DeleteEmailASync(userId);
            await this.repository.DeleteUsernameAsync(dto.username);
            await this.repository.DelteUserHashAsync(userId);
            await this.repository.DeleteUserAsync(userId);


        }
    }
}