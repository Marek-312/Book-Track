namespace User;


using StackExchange.Redis;
using Neo4j.Driver;
using Neo4j.Driver.Mapping;

public class Users
{
    private readonly IDatabase redis;
    private readonly IDriver Neo;

    public Users(IConnectionMultiplexer connection, IDriver driver)
    {
        Neo = driver;
        redis = connection.GetDatabase();
    }
    public async Task SaveUserHashAsync(User user)
    {
        string userKey = $"user:{user.key}";
        HashEntry[] hashEntries = new HashEntry[]{
            new HashEntry("username",user.username),
            new HashEntry("email", user.email),
            new HashEntry("bio",user.bio),
            new HashEntry("avatarUrl",user.avatarUrl),
            new HashEntry("joinedAt",user.joinedAt)
        };
        await redis.HashSetAsync(userKey, hashEntries);
    }
    public async Task<User?> SaveUserAsync(User user)
    {
        string cypher = @"
            CREATE (u:User {
                id: $user.Id,
                username: $user.Username,
                email: $user.Email,
                bio: $user.Bio,
                avatarUrl: $user.AvatarUrl,
                joinedAt: $user.JoinedAt
            })
            RETURN u";
        var newCreatedUser = await Neo.ExecutableQuery(cypher).WithParameters(new { user }).ExecuteAsync().AsObjectsAsync<User?>();
        return newCreatedUser.FirstOrDefault();

    }
    public async Task<Dictionary<int, User>> FindUserAsync(string key)
    {
        RedisValue returnValue;
        return await redis.HashGetAsync(key, returnValue);
    }
}