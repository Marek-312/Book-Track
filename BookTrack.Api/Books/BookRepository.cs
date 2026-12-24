namespace Books;

using System.Globalization;
using StackExchange.Redis;
using Neo4j.Driver;
using Neo4j.Driver.Mapping;

public class BookRepository
{
    private readonly IDatabase redisDriver;
    private readonly IDriver neoDriver;
    public BookRepository(IConnectionMultiplexer redis, IDriver driver)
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
                new HashEntry("coverUrl",book.coverUrl ?? ""),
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
            await redisDriver.KeyDeleteAsync($"book:{book.id}");
            await redisDriver.SetRemoveAsync($"title:{book.title}",book.id);
            await redisDriver.SetRemoveAsync($"author:{book.author}",book.id);
            await redisDriver.SetRemoveAsync($"edition:{book.edition}",book.id);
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

    public async Task<IReadOnlyList<Book>> GetAllBooksAsync()
    {
        var ids = await redisDriver.SortedSetRangeByRankAsync(
            "books:top_rated",
            0,
            -1,
            Order.Descending
        );
        var books = await Task.WhenAll(ids.Select(id => FindBookById(id.ToString())));
        return books.Where(book => book != null).Select(book => book!).ToList();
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
        if (result == null || result.All(value => value.IsNull))
        {
            return null;
        }

        string? Field(int index) => result[index].IsNull ? null : result[index].ToString();
        var invariant = CultureInfo.InvariantCulture;

        int? publishedYear = int.TryParse(Field(3), NumberStyles.Integer, invariant, out var parsedYear)
            ? parsedYear
            : null;
        int.TryParse(Field(6), NumberStyles.Integer, invariant, out var numEdition);
        long.TryParse(Field(8), NumberStyles.Integer, invariant, out var amountOfRatings);
        var hasRating = double.TryParse(Field(7), NumberStyles.Float, invariant, out var parsedRating);
        double.TryParse(Field(9), NumberStyles.Float, invariant, out var ratingSum);

        var foundBook = new Book
        {
            id = bookId,
            title = Field(0) ?? string.Empty,
            author = Field(1) ?? string.Empty,
            isbn = Field(2) ?? string.Empty,
            publishedYear = publishedYear,
            coverUrl = string.IsNullOrWhiteSpace(Field(4)) ? null : Field(4),
            edition = Field(5) ?? string.Empty,
            editionNum = numEdition,
            rating = hasRating ? parsedRating : (amountOfRatings == 0 ? -1 : 0),
            amountOfRatings = amountOfRatings,
            ratingSum = ratingSum,
        };

        return foundBook;
    }

    private async Task<double?> GetUserRatingAsync(string userId, string bookId)
    {
        string cypherQuery = """
        MATCH (u:User {id: $userId})-[:POSTED]->(r:Rating)-[:FOR_BOOK]->(b:Book {id: $bookId})
        RETURN r.rateValue AS rating
        LIMIT 1
        """;
        var result = await neoDriver.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId, bookId })
            .ExecuteAsync();
        if (result.Result.Count == 0)
        {
            return null;
        }
        return result.Result[0]["rating"].As<double?>();
    }

    private async Task ApplyRatingDeltaAsync(string bookId, double? oldRating, double newRating)
    {
        var amountIncrement = oldRating.HasValue ? 0L : 1L;
        var ratingSumIncrement = newRating - (oldRating ?? 0);
        var amount = await redisDriver.HashIncrementAsync($"book:{bookId}", "amountOfRatings", amountIncrement);
        var sum = await redisDriver.HashIncrementAsync($"book:{bookId}", "ratingSum", ratingSumIncrement);
        var average = amount > 0 ? sum / amount : -1;
        await redisDriver.HashSetAsync($"book:{bookId}", "rating", average);
        await redisDriver.SortedSetAddAsync("books:top_rated", bookId, Math.Max(average, 0));
    }

    //adds a rating by a user, replacing that user's previous rating if there was one
    public async Task<bool> UpsertRatingAsync(string userId, string bookId, double newRating)
    {
        var oldRating = await GetUserRatingAsync(userId, bookId);
        var ratingId = $"{userId}_{bookId}";
        string cypherQuery = """
        MATCH (a:User {id: $userId})
        MATCH (b:Book {id: $bookId})
        MERGE (r:Rating {id: $ratingId})
        ON CREATE SET r.createdAt = datetime()
        ON MATCH SET r.updatedAt = datetime()
        SET r.rateValue = $newRating
        MERGE (a)-[:POSTED]->(r)
        MERGE (r)-[:FOR_BOOK]->(b)
        RETURN count(r) AS updated
        """;
        await neoDriver.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId, bookId, ratingId, newRating })
            .ExecuteAsync();
        await ApplyRatingDeltaAsync(bookId, oldRating, newRating);
        return true;
    }

    public async Task<Dictionary<string, string>> FindTopNRatings(long N)
    {
        var result = await redisDriver.SortedSetRangeByRankWithScoresAsync(
            "books:top_rated",
             0,
             N - 1,
             Order.Descending,
             CommandFlags.None
        );

        Dictionary<string, string> returnValue = new Dictionary<string, string>();
        foreach (var a in result)
        {
            returnValue.Add(a.Element, a.Score.ToString(CultureInfo.InvariantCulture));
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

        var oldRating = newRating.HasValue ? await GetUserRatingAsync(userId, bookId) : null;
        var ratingId = $"{userId}_{bookId}";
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

                MERGE (r:Rating {id: $ratingId})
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
            ratingId,
            newRating,
            rating = rateText
        };

        var result = await neoDriver.ExecutableQuery(cypherQuery)
            .WithParameters(parameters)
            .ExecuteAsync();

        var success = result.Result.Count > 0 && result.Result[0]["success"].As<bool>();
        if (success && newRating.HasValue)
        {
            await ApplyRatingDeltaAsync(bookId, oldRating, newRating.Value);
        }
        return success;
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

    public async Task<IReadOnlyList<UserBookState>> GetUserBookStatesAsync(string userId)
    {
        string cypherQuery = """
        MATCH (u:User {id: $userId})-[rel:WANTS_TO_READ|STARTED_READING|HAS_READ]->(b:Book)
        OPTIONAL MATCH (u)-[:POSTED]->(r:Rating)-[:FOR_BOOK]->(b)
        RETURN
            b.id AS bookId,
            type(rel) AS status,
            r.rateValue AS myRating,
            r.rateText AS myReview
        ORDER BY rel.createdAt DESC
        """;

        var result = await neoDriver.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId })
            .WithMap(record => new UserBookState
            {
                BookId = record["bookId"].As<string>(),
                Status = record["status"].As<string>(),
                MyRating = record["myRating"].As<double?>(),
                MyReview = record["myReview"].As<string?>()
            })
            .ExecuteAsync();

        return result.Result;
    }
    //to do
    // diary sistem

}
