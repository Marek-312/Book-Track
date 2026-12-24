using Redis.OM.Modeling;

namespace User;

[Document]
public class User
{
    [RedisIdField]
    [Indexed]
    public required string id { get; set; }
    [Indexed(Aggregatable = true)]
    public string? username { get; set; }


    public required string password{get;set;}


    [Indexed(Aggregatable = true)]
    public string? email { get; set; }
    [Indexed(Aggregatable = true)]
    public string? bio { get; set; }

    [Indexed(Aggregatable = true)]
    public string? avatarUrl { get; set; }
    [Indexed(Aggregatable = true)]
    public string? joinedAt { get; set; }
}

public class UserSearchDTO
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Relationship { get; set; } = "none";
}
