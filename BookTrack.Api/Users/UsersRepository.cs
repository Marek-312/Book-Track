namespace User;


using StackExchange.Redis;
using Neo4j.Driver;
using Neo4j.Driver.Mapping;
using System.ComponentModel.DataAnnotations;
//model is made in a way that we store in both databases but only check whether user exists in one(redis) because it
// is faster and it is redundandt to check others
public class UserRepository
{
    private readonly IDatabase redis;
    private readonly IDriver Neo;

    public UserRepository(IConnectionMultiplexer connection, IDriver driver)
    {
        Neo = driver;
        redis = connection.GetDatabase();
    }
    //this is where we create user
    public async Task<bool> CreateUserAsync(User user){

        try{

            //redis side
            var hash=new HashEntry[]{
                new HashEntry("username",user.username.Trim().ToLowerInvariant()),
                new HashEntry("email",user.email.Trim().ToLowerInvariant()),
                new HashEntry("bio",user.bio?? ""),
                new HashEntry("password",user.password),
                new HashEntry("avatarUrl",user.avatarUrl?? ""),
                new HashEntry("joinedAt",user.joinedAt?? "")

            };
            //2 key value pairs for findig keys and checking wheteher user exists or not
            // Here we create redis transaction with 2 conditions
            var redisTx=redis.CreateTransaction();
            redisTx.AddCondition(Condition.KeyNotExists(user.email.Trim().ToLowerInvariant()));
            redisTx.AddCondition(Condition.KeyNotExists(user.username.Trim().ToLowerInvariant()));
            //saving do database
            redisTx.StringSetAsync(user.username.Trim().ToLowerInvariant(),user.id);
            redisTx.StringSetAsync(user.email.Trim().ToLowerInvariant(),user.id);
            redisTx.HashSetAsync($"user:{user.id}",hash);
            //neo4j side where we only store user key and its username
            var committed = await redisTx.ExecuteAsync();
            if (!committed)
            {
                return false;
            }

            //neo side
            string cypherQuery="""
            Create(u:User{
            id:$id,
            username:$username
            })
            """;
            var parameters=new {
                id=user.id,
                username=user.username.Trim().ToLowerInvariant()
            };
            await Neo.ExecutableQuery(cypherQuery).WithParameters(parameters).ExecuteAsync();
            return true;
        }

        catch(RedisException){
            await redis.KeyDeleteAsync(new RedisKey[] {
                user.email.Trim().ToLowerInvariant(),
                user.username.Trim().ToLowerInvariant(),
                $"user:{user.id}"
            });
            return false;
        }
        catch (TransientException)
        {
            await redis.KeyDeleteAsync(new RedisKey[] {
                user.email.Trim().ToLowerInvariant(),
                user.username.Trim().ToLowerInvariant(),
                $"user:{user.id}"
            });

            return false;
        }
    }
    //this is where we check if user exists by a name or a surname
    // it could  be used in checking duplicates
    // if it does exist we return his id
    //
    public async Task<string?> GetKeyUsernameKeyAsync(string username){
        var result= await redis.StringGetAsync(username.Trim().ToLowerInvariant());

        if(result.IsNull){
            return null;
        }

        else{
            return result;
        }
    }

    public async Task<string?>GetKeyEmailKeyAsync(string email){
        var result= await redis.StringGetAsync(email.Trim().ToLowerInvariant()  );

        if(result.IsNull){
            return null;
        }

        else{
            return result;
        }
    }
    public async Task<bool>CheckEmailAndUsername(string email,string username){
        var res1=await GetKeyEmailKeyAsync(email);
        if(res1!=null){
            return true;
        }

        var res2=await GetKeyUsernameKeyAsync(username);
        if(res2!=null){
            return true;
        }

        return false;
    }
    public async Task<bool>CheckEmailAndUsername(string emailOrUsername){

        return await this.CheckEmailAndUsername(emailOrUsername,emailOrUsername);

    }

    public async Task<string?> GetUserPasswordHash(string identifier){

        var res1=await redis.HashGetAsync($"user:{identifier}","password");

        return res1;

    }

    public async Task<string?> GetUserIdByIdentifierAsync(string identifier)
    {

        return identifier.Contains('@')
            ? await GetKeyEmailKeyAsync(identifier)
            : await GetKeyUsernameKeyAsync(identifier);

    }

    public async Task<User?>GetUserHash(string userId){
        RedisValue []fields={"username","email","bio","avatarUrl","joinedAt"};
        RedisValue []returnValues= await redis.HashGetAsync($"user:{userId}",fields);

        if(returnValues.All(v => v.IsNull)){
            return null;
        }

        var user=new User{
            id=userId,//for testing
            username=(string?)returnValues[0]??String.Empty,
            password=String.Empty,
            email=(string?)returnValues[1]??String.Empty,
            bio=(string?)returnValues[2]??String.Empty,
            avatarUrl=(string?)returnValues[3]??String.Empty,
            joinedAt=(string?)returnValues[4]??String.Empty
        };
        return user;
    }

    public async Task<IReadOnlyList<UserSearchDTO>> SearchUsersAsync(string userId, string query)
    {
        var normalizedQuery = (query ?? string.Empty).Trim().ToLowerInvariant();
        string cypherQuery = """
        MATCH (me:User {id: $userId}), (u:User)
        WHERE u.id <> $userId
          AND ($q = '' OR toLower(coalesce(u.username, '')) CONTAINS $q)
        RETURN
            u.id AS id,
            u.username AS username,
            CASE
                WHEN EXISTS { MATCH (me)-[:FOLLOWS]-(u) } THEN 'friends'
                WHEN EXISTS { MATCH (me)-[:REQUEST_TO_FOLLOW]->(u) } THEN 'request_sent'
                WHEN EXISTS { MATCH (u)-[:REQUEST_TO_FOLLOW]->(me) } THEN 'request_received'
                ELSE 'none'
            END AS relationship
        ORDER BY username
        LIMIT 50
        """;
        var result = await Neo.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId, q = normalizedQuery })
            .WithMap(record => new UserSearchDTO
            {
                Id = record["id"].As<string>(),
                Username = record["username"].As<string?>() ?? string.Empty,
                Relationship = record["relationship"].As<string>() ?? "none"
            })
            .ExecuteAsync();
        return result.Result;
    }
}
