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
    public async Task<User?> FindUserAsync(string key)
    {
        string cypher = @"
            MATCH (u:User {id: $id})
            RETURN u";
        var result = Neo.ExecutableQuery(cypher).WithParameters(new { key }).ExecuteAsync();
        var objects = await result.AsObjectsAsync<User?>();
        return objects.FirstOrDefault();
    }
    public async Task<User?> FindUserHashAsync(string key)
    {

        HashEntry[] returnValues = await redis.HashGetAllAsync($"user:{key}");
        if (returnValues.Length == 0)
        {
            return null;
        }

        var x = returnValues.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
        return new User
        {
            key = x.GetValueOrDefault("key", key),
            username = x.GetValueOrDefault("username", string.Empty),
            email = x.GetValueOrDefault("email", string.Empty),
            bio = x.GetValueOrDefault("bio", string.Empty),
            avatarUrl = x.GetValueOrDefault("avatarUrl", string.Empty),
            joinedAt = x.GetValueOrDefault("joinedAt", string.Empty)
        };

    }
}