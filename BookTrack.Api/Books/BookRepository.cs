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
    public async Task<bool> SaveBookAsync(Book book)//finished service
    {
        try
        {
            string bookKey = $"book:{book.id}";
            HashEntry[] hashEntries = new HashEntry[]{
                new HashEntry("title", book.title),
                new HashEntry("author", book.author),
                new HashEntry("isbn",book.isbn),
                new HashEntry("publishedYear",book.publishedYear.ToString()),
                new HashEntry("coverUrl",book.coverUrl),
                new HashEntry("edition",book.edition),
                new HashEntry("editionNum",book.editionNum.ToString()),
                new HashEntry("rating",book.rating.ToString()),
                new HashEntry("amountOfRatings",book.amountOfRatings.ToString()),
                new HashEntry("ratingSum",book.ratingSum.ToString())
            };


            var redisTx = redisDriver.CreateTransaction();
            redisTx.HashSetAsync(bookKey, hashEntries);
            redisTx.SetAddAsync($"title:{book.title}", book.id);//skup kljuceva cije knjige imaju takav atribut
            redisTx.SetAddAsync($"author:{book.author}", book.id);
            redisTx.SetAddAsync($"edition:{book.edition}", book.id);
            redisTx.SortedSetAddAsync("books:top_rated", book.id, 0);

            await redisTx.ExecuteAsync();

            string cypherQuery = """
            Create(u:Book{
            id:$id,
            title:$title,
            author:$author
            })
            """;
            var parameters = new
            {
                id = book.id,
                title = book.title,
                author = book.author
            };
            await neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();
            return true;
        }
        catch (RedisException)
        {
            await redisDriver.KeyDeleteAsync($"book:{book.id}");
            await redisDriver.SetRemoveAsync($"title:{book.title}",book.id);
            await redisDriver.SetRemoveAsync($"author:{book.author}",book.id);
            await redisDriver.SetRemoveAsync($"edition:{book.edition}",book.id);
            await redisDriver.SortedSetRemoveAsync("books:top_rated", book.id);

            return false;
        }
        catch (TransientException ex)
        {
            await redisDriver.KeyDeleteAsync(new RedisKey[] { book.id });
            await redisDriver.SortedSetRemoveAsync($"title:{book.title}",book.id);
            await redisDriver.SortedSetRemoveAsync($"author:{book.author}",book.id);
            await redisDriver.SortedSetRemoveAsync("books:top_rated", book.id);

            return false;
        }

    }
    public async Task<string[]?> FindBooksIdByTitleAsync(string bookTitle)//finished service
    {
        var result =await  redisDriver.SetMembersAsync($"title:{bookTitle}");
        string[] stringResult = result.Select(x=>x.ToString()).ToArray();
        return stringResult;
    }
    public async Task<string[]?> FindBooksIdByAuthorAsync(string author)//finished service
    {
        var result = await redisDriver.SetMembersAsync($"author:{author}");
        string[] stringResult = result.Select(x=>x.ToString()).ToArray();
        return stringResult;
    }
    //ovde vadimo presek skupova ako je skup prazan onda takva knjiga ne postoji
    // razlog jer knjiga moze da ima vise izdanja i isti naziv i autora ali razlicito izdanje takodje ako je isti isbn to jje ista knjiga
    // npr bibliija ima istog autora i isti naslov ali razlicita izdanja
    public async Task<string[]?>CheckWhetherBookExists(BookCreateDTO book){//finished service
        var presek=await redisDriver.SetCombineAsync(SetOperation.Intersect,new RedisKey[]{$"title:{book.title}",$"author:{book.author}",$"edition:{book.edition}"},CommandFlags.None);
        string [] stringResult=presek.Select(x=>x.ToString()).ToArray();
        return stringResult;
    }

    public async Task<string[]?>CheckWhetherBookExistsByNameAndAuthor(string title,string author){//finished service

        var presek=await redisDriver.SetCombineAsync(SetOperation.Intersect,new RedisKey[]{$"title:{title}",$"author:{author}"},CommandFlags.None);

        string [] stringResult=presek.Select(x=>x.ToString()).ToArray();

        return stringResult;
    }




    public async Task<Book?> FindBookById(string bookId)
    {
        RedisValue[] bookFields =
        [
            "title",
            "author",
            "isbn",
            "publishedYear",
            "coverUrl",
            "edition",
            "editionNum",
            "rating",
            "amountOfRatings",
            "ratingSum"
        ];
        var result = await redisDriver.HashGetAsync($"book:{bookId}", bookFields);
        if (result == null)
        {
            return null;
        }
        long.TryParse(result[8].ToString(), out long amountOfRatings);
        int.TryParse(result[6].ToString(), out int numEdition);
        var foundBook = new Book
        {
            id = bookId,
            title = result[0].ToString(),
            author = result[1].ToString(),
            isbn = result[2].ToString(),
            publishedYear = Convert.ToInt32(result[3].ToString()),
            coverUrl = result[4].ToString(),
            edition = result[5].ToString(),
            editionNum = numEdition,
            rating = Convert.ToDouble(result[7].ToString()),
            amountOfRatings = amountOfRatings,
            ratingSum = Convert.ToDouble(result[9].ToString()),
        };

        return foundBook;
    }
    //dodaj ratings za ovo kasnije
    public async Task<bool> AddRating(string bookId, double newRating) //finished service
    {
        //long one=1;
        long incrNumber = await redisDriver.HashIncrementAsync($"book:{bookId}", "amountOfRatings", 1, CommandFlags.None);
        double ratSum = await redisDriver.HashIncrementAsync($"book:{bookId}", "ratingSum", newRating, CommandFlags.None);
        double newWholeRating = ratSum/incrNumber ;
        await redisDriver.SortedSetAddAsync("books:top_rated", bookId, newWholeRating);
        return await redisDriver.HashSetAsync($"book:{bookId}", "rating", newWholeRating);

    }
    public async Task<Dictionary<string, string>> FindTopNRatings(long N)
    {
        var result = await redisDriver.SortedSetRangeByRankWithScoresAsync(
            "books:top_rated",
             0,
             N,
             0,
             CommandFlags.None
        );

        Dictionary<string, string> returnValue = new Dictionary<string, string>();
        foreach (var a in result)
        {
            returnValue.Add(a.Element, a.Score.ToString());
        }
        return returnValue;
    }
    //Here we log we have read a book
    //start reading a book
    public async Task StartReadingABook(string userId, string bookId)
    {
        string cypherQuery = """
        MATCH (a:User {id: $userId})
        MATCH (b:Book {id: $bookId})
        OPTIONAL MATCH (a)-[old:WANTS_TO_READ|HAS_READ]->(b)
        DELETE old
        MERGE (a)-[r:STARTED_READING]->(b)
        ON CREATE SET r.createdAt = datetime()
        ON MATCH SET r.updatedAt = datetime()
        RETURN a, b
        """;
        var parameters = new
        {
            userId = userId,
            bookId = bookId
        };

        await neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();

    }
    // want to read a book
    public async Task WantsToRead(string userId, string bookId)
    {
        string cypherQuery = """
        MATCH (a:User {id: $userId})
        MATCH (b:Book {id: $bookId})
        OPTIONAL MATCH (a)-[old:STARTED_READING|HAS_READ]->(b)
        DELETE old
        MERGE (a)-[r:WANTS_TO_READ]->(b)
        ON CREATE SET r.createdAt = datetime()
        ON MATCH SET r.updatedAt = datetime()
        RETURN a, b
        """;
         var parameters = new
        {
            userId = userId,
            bookId = bookId
        };

        await neoDriver.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();

    }
    // finished reading a book
    public async Task<bool> HasReadABook(
        string userId,
        string bookId,
        double? newRating = null,
        string rateText = null)
    {
        if (newRating.HasValue && (newRating < 1 || newRating > 5))
            throw new ArgumentOutOfRangeException(nameof(newRating));

            string cypherQuery = """
            MATCH (a:User {id: $userId})
            MATCH (b:Book {id: $bookId})

            OPTIONAL MATCH (a)-[old:WANTS_TO_READ|STARTED_READING]->(b)
            DELETE old

            MERGE (a)-[readRel:HAS_READ]->(b)
            ON CREATE SET readRel.createdAt = datetime()
            ON MATCH SET readRel.updatedAt = datetime()

            WITH a, b

            FOREACH (_ IN CASE
                WHEN $newRating IS NOT NULL OR
                     ($rating IS NOT NULL AND trim($rating) <> '')
                THEN [1] ELSE [] END |

                MERGE (r:Rating {id: $userId + '_' + $bookId})
                ON CREATE SET r.createdAt = datetime()
                ON MATCH SET r.updatedAt = datetime()

                MERGE (a)-[:POSTED]->(r)
                MERGE (r)-[:FOR_BOOK]->(b)

                FOREACH (__ IN CASE
                    WHEN $newRating IS NOT NULL THEN [1]
                    ELSE [] END |
                    SET r.rateValue = $newRating
                )

                FOREACH (__ IN CASE
                    WHEN $rating IS NOT NULL AND trim($rating) <> ''
                    THEN [1] ELSE [] END |
                    SET r.rateText = $rating
                )
            )

            RETURN count(b) > 0 AS success
            """;

        var parameters = new
        {
            userId,
            bookId,
            newRating,
            rating = rateText
        };

        var result = await neoDriver.ExecutableQuery(cypherQuery)
            .WithParameters(parameters)
            .ExecuteAsync();

        return result.Result.Count > 0;
    }
    public async Task<bool>HasUserReadThisBook(string userId, string bookId){
        string cypherQuery="""
        MATCH (a:User {id: $userId})
        MATCH (b:Book {id: $bookId})
        RETURN EXISTS {
            MATCH (a)-[:HAS_READ]->(b)
        } AS hasRead
        """;

        var result =await neoDriver.ExecutableQuery(cypherQuery).WithParameters(new {userId,bookId}).ExecuteAsync();
        var hasRead=result.Result.Single().Get<bool>("hasRead");
        return hasRead;
    }
    //to do
    // diary sistem

}
