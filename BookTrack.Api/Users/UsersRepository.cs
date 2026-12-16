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
            await redisTx.ExecuteAsync();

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
            await redis.KeyDeleteAsync(new RedisKey[] { user.email, user.username, user.id });
            return false;
        }
        catch (TransientException ex)
        {
            await redis.KeyDeleteAsync(new RedisKey[] { user.email, user.username, user.id });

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
        bool result=true;

        if(res1==null){
            return  false;
        }

        var res2=await GetKeyUsernameKeyAsync(username);
        if(res2==null){
            return false;
        }

        return result ;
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
}
