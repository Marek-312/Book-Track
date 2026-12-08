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
        redisDriver = redis.GetDatabase();
        neoDriver = driver;
    }
    //redis save
    public async Task<bool> SaveBookAsync(Book book)
    {

        string bookKey = $"book:{book.id}";
        HashEntry[] hashEntries = new HashEntry[]{
            new HashEntry("title", book.title),
            new HashEntry("author", book.author),
            new HashEntry("isbn",book.isbn),
            new HashEntry("publishedYear",book.publishedYear.ToString()),
            new HashEntry("coverUrl",book.coverUrl)
        };


        var redisTx=redisDriver.CreateTransaction();
        redisTx.HashSetAsync(bookKey, hashEntries);
        redisTx.SortedSetAddAsync("books:top_rated", book.id, book.rating);
        await redisTx.ExecuteAsync();
        try{
        string cypherQuery="""
        Create(u:Book{
        id:$id,
        title:$title,
        author:$author
        })
        """;
        var parameters=new {
            id=book.id,
            title=book.title,
            autho=book.author
        };
        await Neo.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();
        return true;
        catch(Exception){
            await redisDriver.KeyDeleteAsync(new RedisKey[] { book.id});
            await redisDriver.SortedSetRemove("books:top_rated", book.id);
            throw;
        }

    }

    //neo4j save

}
