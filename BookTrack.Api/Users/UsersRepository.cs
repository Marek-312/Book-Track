namespace User;


using StackExchange.Redis;
using Neo4j.Driver;
using Microsoft.VisualBasic;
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
    public async Task SaveUsers(User user)
    {

    }
    public async Task<Dictionary<string, string>> GetBookAsync(string id)
    {
        HashEntry[] entries = await redis.HashGetAllAsync($"user:{id}");
        return entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
    }
}