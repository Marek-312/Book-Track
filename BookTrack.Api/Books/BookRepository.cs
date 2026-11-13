namespace Books;

using StackExchange.Redis;
using Neo4j.Driver;
using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver.Mapping;

public class BookRepository
{
    private readonly IDatabase dataBase;
    private readonly IDriver neoDriver;
    BookRepository(IConnectionMultiplexer redis, IDriver driver)
    {
        dataBase = redis.GetDatabase();
        neoDriver = driver;
    }
    //redis save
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
    //neo4j save
    public async Task SaveBookAsyncTitle(string id, string title)
    {
        string cypher = @"CREATE(b:book{
            key:$book.id,
            title:$book.title,
        })";
        await neoDriver.ExecutableQuery(cypher).WithParameters(new { id, title }).ExecuteAsync();
    }
    public async Task<Dictionary<string, string>?> GetBookAsync(string id)
    {
        HashEntry[] entries = await dataBase.HashGetAllAsync($"book:{id}");
        return entries.ToDictionary(e => e.Name.ToString(), e => e.Value.ToString());
    }
    public async Task<Dictionary<string, string>?> GetBookAsyncTItle(string id)
    {
        string cypher = @" MATCH (u:Book {id: $id})
            RETURN u";
        var res = neoDriver.ExecutableQuery(cypher).WithParameters(new { id }).ExecuteAsync();
        var result = await res.AsObjectsAsync<Dictionary<string, string>>();
        return result.FirstOrDefault();
    }

}