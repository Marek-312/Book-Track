using StackExchange.Redis;
using System.Text.json;

public class RedisRepository<T>:IRepository<T> where T:class{
    private static readonly IDataBase _db;//ovo je instanca baze

    public RedisRepository(IConnectionMultiplexer mux){
        _db=mux.GetDatabase();
    }
    public async Task SetAsync(string key,T value){
        string json = JsonSerializer.Serialize(value);
        await _database.StringSetAsync(key, json, expiry);
    }
     public async Task<T?> GetAsync(string key)
    {
        RedisValue value = await _database.StringGetAsync(key);
        
        if (!value.HasValue)
            return null;

        // Deserijalizujemo JSON nazad u C# objekat
        return JsonSerializer.Deserialize<T>(value!);
    }

    public async Task<bool> DeleteAsync(string key)
    {
        return await _database.KeyDeleteAsync(key);
    }
}