using Redis.OM.Modeling;

namespace User;


public class User
{

    public required string key { get; set; }
    public string? username { get; set; }
    public string? email { get; set; }
    public string? bio { get; set; }
    public string? avatarUrl { get; set; }
    public string? joinedAt { get; set; }
}