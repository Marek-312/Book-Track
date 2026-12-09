namespace Books;

using StackExchange.Redis;
using Neo4j.Driver;
using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver.Mapping;

public class BookRepository
{
    private readonly IDatabase redisDriver;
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
            new HashEntry("coverUrl",book.coverUrl),
            new HashEntry("rating",book.rating.ToString()),
            new HashEntry("amountOfRatings",book.amountOfRatings.ToString()),
            new HashEntry("ratingSum",book.ratingSum.ToString())
        };


        var redisTx=redisDriver.CreateTransaction();
        redisTx.HashSetAsync(bookKey, hashEntries);
        redisTx.StringSetAsync($"title:{book.title}",book.id);
        redisTx.StringSetAsync($"author:{book.author}",book.id);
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
            await neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();
            return true;
        }
        catch(Exception){
            await redisDriver.KeyDeleteAsync(new RedisKey[] { book.id,$"title:{book.title}"});
            await redisDriver.SortedSetRemoveAsync("books:top_rated", book.id);

            return false;
        }

    }
    public async Task<string?>FindBookIdByTitleAsync(string bookTitle){
        var result =redisDriver.StringGetAsync($"title:{bookTitle}");
        return result.ToString();
    }

    public async Task<string?>FindBookIdByAuthorAsync(string author){
        var result =redisDriver.StringGetAsync($"author:{author}");
        return result.ToString();
    }

    public async Task<bool> AddRating(string bookId,double newRating){
        //long one=1;
        long incrNumber =await redisDriver.HashIncrementAsync($"book:{bookId}","amountOfRatings",1,CommandFlags.None);
        double ratSum=await redisDriver.HashIncrementAsync($"book:{bookId}","ratingSum",newRating,CommandFlags.None);
        double newWholeRating=incrNumber/ratSum;
        await redisDriver.SortedSetAddAsync("books:top_rated", bookId, newWholeRating);
        return await redisDriver.HashSetAsync($"book:{bookId}","rating",newWholeRating);

    }
    public async Task<Dictionary<string,string>>FindTopNRatings(long N){
        var result=  await  redisDriver.SortedSetRangeByRankWithScoresAsync(
            "books:top_rated",
             0,
             N,
             0,
             CommandFlags.None
        );

        Dictionary<string, string> returnValue = new Dictionary<string, string>();
        foreach(var a in result){
            returnValue.Add(a.Element,a.Score.ToString());
        }
        return returnValue;
    }
    //Here we log we have read a book
    //start reading a book
    public async Task StartReadingABook(string userId,string bookId){
        string cypherQuery="""
        MATCH(a:User {id:$userId})
        MATCH(b:Book {id:$BookId})
        OPTIONAL MATCH (a)-[old:WANTS_TO_READ|HAS_READ]->(b)
                DELETE old

        merge (a)-[r:STARTED_READING ]->(b)
        """;
        var parameters=new{
            userId=userId,
            bookId=bookId
        };

        await  neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();

    }
    // want to read a book
    public async Task WantsToRead(string userId,string bookId){
        string cypherQuery="""
        MATCH(a:User {id:$userId})
        MATCH(b:Book {id:$BookId})
        OPTIONAL MATCH (a)-[old:STARTED_READING|HAS_READ]->(b)
                DELETE old
        merge (a)-[r:WANTS_TO_READ ]->(b)
        """;
        var parameters=new{
            userId=userId,
            bookId=bookId
        };

        await  neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();

    }
    // finished reading a book
    public async Task HasReadABook(string userId,string bookId,string rateText,double newRating){
        //add that the book has been read
        string cypherQuery="""
        MATCH(a:User {id:$userId})
        MATCH(b:Book {id:$bookId})
        OPTIONAL MATCH (a)-[old:STARTED_READING|HAS_READ]->(b)
                DELETE old
        merge (a)-[r:HAS_READ]->(b)
        """;
        var parameters=new{
            userId=userId,
            bookId=bookId
        };

        await  neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();
        //add rating in numbers
        await AddRating(bookId,newRating);
        //add rating in text
        string cypherQuery2="""
        MATCH (a:User {id: $userId})
        MATCH (b:Book {id: $bookId})
        MERGE (a)-[:POSTED]->(r:Rating)-[:FOR_BOOK]->(b)
        SET r.rateText = $rating
        """;
        var parameters2=new{
            userId=userId,
            bookId=bookId
        };
        await  neoDriver.ExecutableQuery(cypherQuery2).WithParameters(parameters2).ExecuteAsync();


    }
}
