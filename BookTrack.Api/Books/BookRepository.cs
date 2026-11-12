namespace Books;

using StackExchange.Redis;

public class BookRepository
{
    private readonly IDatabase dataBase;
    BookRepository(IConnectionMultiplexer redis)
    {
        dataBase = redis.GetDatabase();
    }
    public async Task SaveBookAsync(Book book)
    {

        string bookKey = $"book:{book.id}";
        HashEntry[] hashEntries = new HashEntry[]{
            new HashEntry("title", book.title),
            new HashEntry("author", book.author),
            new HashEntry("isbn",book.isbn),
            new HashEntry("publishedYear",book.publishedYear.ToString()),
            new HashEntry("coverUrl",book.coverUrl)
        };
        await dataBase.HashSetAsync(bookKey, hashEntries);

        await dataBase.SortedSetAddAsync("books:top_rated", book.id, book.rating);

    }

    public async Task<Dictionary<string, string>> GetBookAsync(string id)
    {
        HashEntry[] entries = await dataBase.HashGetAllAsync($"book:{id}");
        return entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
    }

}