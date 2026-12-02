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
        try{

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
        catch {
            await redis.KeyDeleteAsync(new RedisKey[] { user.email, user.username, user.id });
            throw;
        }
    }
    //this is where we check if user exists by a name or a surname
    // it could  be used in checking duplicates
    // if it does exist we return his id
    //
    public async Task<string?> GetKeyUsernameAsync(string username){
        var result= await redis.StringGetAsync(username.Trim().ToLowerInvariant());
        if(result.IsNull){
            return null;
        }
        else{
            return result;
        }
    }

    public async Task<string?>GetKeyEmailAsync(string email){
        var result= await redis.StringGetAsync(email.Trim().ToLowerInvariant()  );
        if(result.IsNull){
            return null;
        }
        else{
            return result;
        }
    }
    public async Task<bool>CheckEmailAndUsername(string email,string username){
        var res1=await GetKeyEmailAsync(email);
        if(res1==null){
            return false;
        }
        var res2=await GetKeyUsernameAsync(username);
        if(res2==null){
            return false;
        }
        return true;
    }
    public async Task<bool>CheckEmailAndUsername(string emailOrUsername){
        return await this.CheckEmailAndUsername(emailOrUsername,emailOrUsername);
    }
    private  async Task<string?>GetPasswordHashEmail(string email){

        var res=await redis.StringGetAsync(email.Trim().ToLowerInvariant());
        if(!res.HasValue){
            return null;
        }
        var resUser=await redis.HashGetAsync($"user:{res.ToString()}","password");
        //if resUser returns a null there is an internal server UserRepository
        // zato sto onda redis string i hash nisu konzistentni sto nam pravi velike probleme
        if(!resUser.HasValue){
            throw new Exception("Internal error");

        }


        return resUser.ToString();

    }
    private  async Task<string?>GetPasswordHashUserName(string username){

        var res=await redis.StringGetAsync(username.Trim().ToLowerInvariant());
        if(!res.HasValue){
            return null;
        }
        var resUser=await redis.HashGetAsync($"user:{res.ToString()}","password");
        //if resUser returns a null there is an internal server UserRepository
        // zato sto onda redis string i hash nisu konzistentni sto nam pravi velike probleme
        if(!resUser.HasValue){
            throw new Exception("Internal error");
        }


        return resUser.ToString();

    }
    public async Task<string?>CheckPasswordUser(string userNameOrEmail,string passwordHash){
        string lower=userNameOrEmail.Trim().ToLowerInvariant();
        var res1=await GetPasswordHashUserName(lower);
        if(res1==null){
            return null;
        }
        else{
            return res1.ToString();
        }

        var res2=await GetPasswordHashEmail(lower);
        if(res2==null){
            return null;
        }
        else{
            return res2.ToString();
        }

    }
}
