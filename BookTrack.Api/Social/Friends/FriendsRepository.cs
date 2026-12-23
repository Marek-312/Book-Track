namespace Friends;


using StackExchange.Redis;
using Neo4j.Driver;
using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver.Mapping;

public class FriendsRepository{
    private readonly IDatabase _redis;
    private readonly IDriver _neo;
    public FriendsRepository(IConnectionMultiplexer redis,IDriver neo){
        _redis=redis.GetDatabase();
        _neo=neo;
    }
    //fix folow and implement send friend request and rejection
    // i to je otprilike to, tadaaaa
    // UU mozda da dodamo ne?da? ne , ovako  da dodamo samo send request i reject i accept request i da dodamo samo stavke i tjt
    public async Task<bool>SendAFriendRequestAsync(string userId,string friendUserId){
        string cypherQuery="""
        MATCH(u:User{id:$userId}),
        MATCH(f:User{id:$friendUserId}),
        MERGE (u)-[:REQUEST_TO_FOLLOW]->(f)
        RETURN count(r) AS request_count
        """;

        var res=await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();
        bool changed=res.Summary.Counters.ContainsUpdates;

        return changed;

    }

    public async Task<bool>RefuseFriendRequestAsync(string userId,string friendUserId){
        string cypherQuery="""
        MATCH (u:User {id: $userId})-[r:REQUEST_TO_FOLLOW]->(f:User {id: $friendUserId})
        DELETE r
        RETURN count(r) as refuse_count
        """;
        var res=await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();

        bool changed=res.Summary.Counters.ContainsUpdates;

        if(changed==false){
            return false;
        }


        return res!=null;

    }
    public async Task<bool>AcceptFriendRequestAsync(string userId,string friendUserId){

        string cypherQuery = """
            MATCH (u:User {id: $userId})-[r:REQUEST_TO_FOLLOW]->(f:User {id: $friendUserId})
            DELETE r
            MERGE (u)-[:FOLLOWS]->(f)
            MERGE (f)-[:FOLLOWS]->(u)
            RETURN count(r) AS acceptedCount
            """;
        var res = await _neo.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId, friendUserId })
            .ExecuteAsync();
        bool changed=res.Summary.Counters.ContainsUpdates;
        //each call returns a false after the first one if the parameters are the same , so
        if(changed==false){
            return false;
        }
        return res != null;
    }
    public async Task<bool>UnfolowAFriend(string userId,string friendUserId){
        string cypherQuery="""
        MATCH (u:User {id: $userId})-[r:FOLLOWS]->(f:User {id: $friendUserId})
        DELETE r
        RETURN count(r) as unfolowCount
        """;

        var res=await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();

        bool changed=res.Summary.Counters.ContainsUpdates;

        if(changed==false){
            return false;
        }

        return res!=null;
    }

}
