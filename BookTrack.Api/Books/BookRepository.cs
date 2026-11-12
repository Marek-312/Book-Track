namespace Books;

using StackExchange.Redis;

public class BookRepository
{
    private readonly IDatabase dataBase;
    BookRepository(IConnectionMultiplexer redis)
    {
        dataBase = redis.GetDatabase();
    }
    public async Task<Book?> SaveBookAsync(string id, string title, string Author, double rating, int isbn, int publishedYear, string coverUrl)
    {

        string bookKey = $"book:{id}";
        HashEntry[] hashEntries = new HashEntry[]{
            new HashEntry("title", title),
            new HashEntry("author", Author),
            new HashEntry("isbn",isbn),
            new HashEntry("publishedYear",publishedYear.ToString()),
            new HashEntry("coverUrl",coverUrl)
        };
        await dataBase.HashSetAsync(bookKey, hashEntries);

        await dataBase.SortedSetAddAsync("books:top_rated", id, rating);
    }
    public async Task<
    public async Task<Dictionary<string, string>> GetBookAsync(string id)
    {
        HashEntry[] entries = await dataBase.HashGetAllAsync($"book:{id}");
        return entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
    }

}