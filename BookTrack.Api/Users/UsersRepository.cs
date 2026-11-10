using StackExchange.Redis;

public class Users
{
    private readonly IDatabase database;
    public Users(IConnectionMultiplexer connection)
    {
        database = connection.GetDatabase();
    }
    public async Task SaveUserAsync(string key, string username, string email, string bio, string avatarUrl, string joinedAt)
    {
        string bookKey = $"user:{key}";
        HashEntry[] hashEntries = new HashEntry[]{
            new HashEntry("username",username),
            new HashEntry("email", email),
            new HashEntry("bio",bio),
            new HashEntry("avatarUrl",avatarUrl),
            new HashEntry("joinedAt",joinedAt)
        };
        await database.HashSetAsync(bookKey, hashEntries);
    }
    public async Task<Dictionary<string, string>> GetBookAsync(string id)
    {
        HashEntry[] entries = await database.HashGetAllAsync($"user:{id}");
        return entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
    }
}