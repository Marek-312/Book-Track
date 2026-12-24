using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Auth;
using DotNetEnv;
using Neo4j.Driver;
using StackExchange.Redis;

// Safe to re-run: IDs are deterministic, and data between seeded users and books is reset.
var inv = CultureInfo.InvariantCulture;
const string Password = "Test123!"; // same password for every seeded user (local dev only)

Env.TraversePath().Load();
var redisConn = Env.GetString("ConnectionStrings__Redis", "localhost:6379");
var neoUri = Env.GetString("ConnectionStrings__Neo4j", "bolt://localhost:7687");
var neoUser = Env.GetString("Neo4jSettings__User", "neo4j");
var neoPass = Env.GetString("Neo4jSettings__Password", "SecretPassword123!"); // from docker-compose.yml

using var mux = await ConnectionMultiplexer.ConnectAsync(redisConn);
var redis = mux.GetDatabase();
await using var neo = GraphDatabase.Driver(neoUri, AuthTokens.Basic(neoUser, neoPass));
await neo.VerifyConnectivityAsync();

// ---------- data ----------
string[] usernames = { "marko", "ana", "nikola", "jelena", "stefan", "milica", "luka", "sara" };

var books = new (string Title, string Author, string Isbn, int Year)[]
{
    ("1984", "George Orwell", "9780451524935", 1949),
    ("To Kill a Mockingbird", "Harper Lee", "9780061120084", 1960),
    ("The Hobbit", "J.R.R. Tolkien", "9780547928227", 1937),
    ("Pride and Prejudice", "Jane Austen", "9780141439518", 1813),
    ("Crime and Punishment", "Fyodor Dostoevsky", "9780143058144", 1866),
    ("Dune", "Frank Herbert", "9780441172719", 1965),
    ("The Great Gatsby", "F. Scott Fitzgerald", "9780743273565", 1925),
    ("Brave New World", "Aldous Huxley", "9780060850524", 1932),
    ("Fahrenheit 451", "Ray Bradbury", "9781451673319", 1953),
    ("The Catcher in the Rye", "J.D. Salinger", "9780316769488", 1951),
    ("The Alchemist", "Paulo Coelho", "9780062315007", 1988),
    ("Frankenstein", "Mary Shelley", "9780141439471", 1818),
};
const string Edition = "Paperback";

var userIds = usernames.Select(u => StableId("user:" + u)).ToArray();
var bookIds = books.Select(b => StableId($"book:{b.Title}|{b.Author}")).ToArray();

// ---------- refuse to overwrite real data ----------
for (var i = 0; i < usernames.Length; i++)
{
    foreach (var key in new[] { usernames[i], $"{usernames[i]}@booktrack.test" })
    {
        var existing = await redis.StringGetAsync(key);
        if (!existing.IsNull && existing != userIds[i])
            throw new InvalidOperationException($"'{key}' already belongs to another user. Nothing was written.");
    }
}
for (var i = 0; i < books.Length; i++)
{
    var matches = await redis.SetCombineAsync(SetOperation.Intersect, new RedisKey[]
        { $"title:{books[i].Title}", $"author:{books[i].Author}", $"edition:{Edition}" });
    if (matches.Any(m => m != bookIds[i]))
        throw new InvalidOperationException($"'{books[i].Title}' already exists with another ID. Nothing was written.");
}

// ---------- users ----------
var hasher = new PasswordService(); // the same hasher that login uses
for (var i = 0; i < usernames.Length; i++)
{
    var (id, name) = (userIds[i], usernames[i]);
    var email = $"{name}@booktrack.test";

    await redis.HashSetAsync($"user:{id}", new HashEntry[]
    {
        new("username", name),
        new("email", email),
        new("bio", $"Hi, I'm {name} and I love books."),
        new("password", hasher.HashPassword(Password)),
        new("avatarUrl", ""),
        new("joinedAt", DateTime.UtcNow.AddDays(-90 + i).ToString(inv)),
    });
    await redis.StringSetAsync(name, id);
    await redis.StringSetAsync(email, id);
    await Cypher("MERGE (u:User {id: $id}) SET u.username = $name", new { id, name });
}

// ---------- books ----------
for (var i = 0; i < books.Length; i++)
{
    var (b, id) = (books[i], bookIds[i]);

    await redis.HashSetAsync($"book:{id}", new HashEntry[]
    {
        new("title", b.Title),
        new("author", b.Author),
        new("isbn", b.Isbn),
        new("publishedYear", b.Year.ToString(inv)),
        new("coverUrl", $"https://covers.openlibrary.org/b/isbn/{b.Isbn}-L.jpg"),
        new("edition", Edition),
        new("editionNum", "1"),
    });
    await redis.SetAddAsync($"title:{b.Title}", id);
    await redis.SetAddAsync($"author:{b.Author}", id);
    await redis.SetAddAsync($"edition:{Edition}", id);
    await Cypher("MERGE (b:Book {id: $id}) SET b.title = $title, b.author = $author",
        new { id, title = b.Title, author = b.Author });
}

// ---------- reset relationships between seeded nodes ----------
await Cypher("""
    MATCH (u:User)-[:POSTED]->(r:Rating)-[:FOR_BOOK]->(b:Book)
    WHERE u.id IN $userIds AND b.id IN $bookIds
    DETACH DELETE r
    """, new { userIds, bookIds });
await Cypher("""
    MATCH (u:User)-[r:WANTS_TO_READ|STARTED_READING|HAS_READ]->(b:Book)
    WHERE u.id IN $userIds AND b.id IN $bookIds
    DELETE r
    """, new { userIds, bookIds });
await Cypher("""
    MATCH (a:User)-[r:FOLLOWS|REQUEST_TO_FOLLOW]->(b:User)
    WHERE a.id IN $userIds AND b.id IN $userIds
    DELETE r
    """, new { userIds });

// ---------- reading activity and reviews ----------
var rng = new Random(42);
var sum = new double[books.Length];
var count = new int[books.Length];
string[] reviews = { "Couldn't put it down.", "Slow start, great ending.", "A classic for a reason.", "Not really for me." };

foreach (var userId in userIds)
{
    var picks = Enumerable.Range(0, books.Length).OrderBy(_ => rng.Next()).Take(6).ToArray();
    for (var n = 0; n < picks.Length; n++)
    {
        var bookIndex = picks[n];
        var bookId = bookIds[bookIndex];
        var relation = n < 3 ? "HAS_READ" : n == 3 ? "STARTED_READING" : "WANTS_TO_READ";
        var at = DateTime.UtcNow.AddHours(-rng.Next(1, 24 * 60)).ToString("o", inv);

        await Cypher($$"""
            MATCH (u:User {id: $userId}), (b:Book {id: $bookId})
            MERGE (u)-[r:{{relation}}]->(b)
            SET r.createdAt = datetime($at)
            """, new { userId, bookId, at });

        if (relation != "HAS_READ") continue;

        var rating = (double)rng.Next(2, 6); // 2 to 5
        sum[bookIndex] += rating;
        count[bookIndex]++;

        await Cypher("""
            MATCH (u:User {id: $userId}), (b:Book {id: $bookId})
            MERGE (r:Rating {id: $userId + '_' + $bookId})
            SET r.createdAt = datetime($at), r.rateValue = $rating, r.rateText = $text
            MERGE (u)-[:POSTED]->(r)
            MERGE (r)-[:FOR_BOOK]->(b)
            """, new { userId, bookId, at, rating, text = reviews[rng.Next(reviews.Length)] });
    }
}

// ---------- rating totals in Redis, matching the reviews ----------
for (var i = 0; i < books.Length; i++)
{
    var average = count[i] == 0 ? -1 : sum[i] / count[i]; // the API uses -1 for "not rated"
    await redis.HashSetAsync($"book:{bookIds[i]}", new HashEntry[]
    {
        new("rating", average.ToString(inv)),
        new("ratingSum", sum[i].ToString(inv)),
        new("amountOfRatings", count[i].ToString(inv)),
    });
    await redis.SortedSetAddAsync("books:top_rated", bookIds[i], Math.Max(average, 0));
}

// ---------- friends (indexes into usernames) ----------
foreach (var (a, b) in new[] { (0, 1), (0, 2), (0, 3), (1, 4), (2, 5), (3, 6), (4, 5) })
{
    await Cypher("""
        MATCH (a:User {id: $a}), (b:User {id: $b})
        MERGE (a)-[:FOLLOWS]->(b)
        MERGE (b)-[:FOLLOWS]->(a)
        """, new { a = userIds[a], b = userIds[b] });
}
// pending requests (sender, receiver)
foreach (var (from, to) in new[] { (6, 0), (7, 0), (7, 1) })
{
    await Cypher("""
        MATCH (a:User {id: $from}), (b:User {id: $to})
        MERGE (a)-[:REQUEST_TO_FOLLOW]->(b)
        """, new { from = userIds[from], to = userIds[to] });
}

Console.WriteLine($"Seeded {usernames.Length} users and {books.Length} books.");
Console.WriteLine($"Log in as 'marko' with password '{Password}'.");

Task Cypher(string query, object parameters) =>
    neo.ExecutableQuery(query).WithParameters(parameters).ExecuteAsync();

static string StableId(string key) =>
    new Guid(MD5.HashData(Encoding.UTF8.GetBytes(key))).ToString();
