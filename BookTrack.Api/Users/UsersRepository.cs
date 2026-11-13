namespace User;


using StackExchange.Redis;
using Neo4j.Driver;
using Neo4j.Driver.Mapping;
using System.ComponentModel.DataAnnotations;

public class UserRepository
{
    private readonly IDatabase redis;
    private readonly IDriver Neo;

    public UserRepository(IConnectionMultiplexer connection, IDriver driver)
    {
        Neo = driver;
        redis = connection.GetDatabase();
    }

    public async Task SaveEmail(string email, string id)
    {
        string indexKey = $"idx:email:{email.Trim().ToLowerInvariant()}";

        // Čuvamo mapiranje: email -> userId
        await redis.StringSetAsync(indexKey, id);
    }
    public async Task<string?> GetUserIdByEmail(string email)
    {
        string indexKey = $"idx:email:{email.Trim().ToLowerInvariant()}";
        return await redis.StringGetAsync(indexKey);
    }
    public async Task<bool> EmailExistsAsync(string email)
    {
        string indexKey = $"idx:email:{email.Trim().ToLowerInvariant()}";
        return await redis.KeyExistsAsync(indexKey);
    }
    public async Task<string?> DeleteEmailASync(string email)
    {
        string indexKey = $"";
        return await redis.StringGetDeleteAsync(email);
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
    public async Task DelteUserHashAsync(string key)
    {
        RedisKey key1 = new RedisKey(key);
        await redis.KeyDeleteAsync(key);
    }
    public async Task<User?> SaveUserAsync(User user)
    {
        string cypher = @"
            CREATE (u:User {
                id: $user.Id,
                username: $user.Username,
            })
            RETURN u";
        var newCreatedUser = await Neo.ExecutableQuery(cypher).WithParameters(new { user.key, user.username }).ExecuteAsync().AsObjectsAsync<User?>();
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
    public async Task SaveUsernameAsync(string name, string key)
    {
        string indexKey = $"idx:username:{name}";
        await redis.StringSetAsync(indexKey, key);
    }
    public async Task<string?> GetUsernameASync(string name)
    {
        string indexKey = $"idx:username:{name}";
        return await redis.StringGetAsync(indexKey);

    }
    public async Task DeleteUsernameAsync(string username)
    {

        await redis.KeyDeleteAsync(username);
    }

    public async Task DeleteUserAsync(string id)
    {
        string cypher = @"MATCH (n:User {id:$id})
        DELETE n";
        await Neo.ExecutableQuery(cypher).WithParameters(new { id }).ExecuteAsync();
    }
}