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
    public async Task SaveUserHashAsync(string key, string username, string email, string bio, string avatarUrl, string joinedAt)
    {
        string bookKey = $"user:{key}";
        HashEntry[] hashEntries = new HashEntry[]{
            new HashEntry("username",username),
            new HashEntry("email", email),
            new HashEntry("bio",bio),
            new HashEntry("avatarUrl",avatarUrl),
            new HashEntry("joinedAt",joinedAt)
        };
        await redis.HashSetAsync(bookKey, hashEntries);
    }
    public async Task SaveUsers(string key, string username, string email, string bio, string avatarUrl, string joinedAt)
    {

    }
    public async Task<Dictionary<string, string>> GetBookAsync(string id)
    {
        HashEntry[] entries = await redis.HashGetAllAsync($"user:{id}");
        return entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
    }
}