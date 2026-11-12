namespace Auth;


using User;
using System;

public class AuthService
{
    private readonly UserRepository repository;
    public AuthService(UserRepository repo)
    {
        repository = repo;
    }
    public async Task<bool> RegisterAsync(User user)
    {

        return true;
    }
}