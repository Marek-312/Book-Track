using Redis.OM.Modeling;

namespace User;

[Document]
public class User
{
    [RedisIdField]
    [Indexed]
    public required string key { get; set; }
    [Indexed(Aggregatable = true)]
    public string? username { get; set; }


    [Indexed(Aggregatable = true)]
    public string? email { get; set; }
    [Indexed(Aggregatable = true)]

    public string? bio { get; set; }
    [Indexed(Aggregatable = true)]
    public string? avatarUrl { get; set; }
    [Indexed(Aggregatable = true)]
    public string? joinedAt { get; set; }
}