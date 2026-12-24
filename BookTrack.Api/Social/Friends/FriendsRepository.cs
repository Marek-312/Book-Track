namespace Friends;


using StackExchange.Redis;
using Neo4j.Driver;
using Neo4j.Driver.Mapping;

public class FriendsRepository{
    private readonly IDatabase _redis;
    private readonly IDriver _neo;
    public FriendsRepository(IConnectionMultiplexer redis,IDriver neo){
        _redis=redis.GetDatabase();
        _neo=neo;
    }
    public async Task<bool>SendAFriendRequestAsync(string userId,string friendUserId){
        string cypherQuery="""
        MATCH (u:User {id: $userId}), (f:User {id: $friendUserId})
        WHERE u <> f
        MERGE (u)-[r:REQUEST_TO_FOLLOW]->(f)
        RETURN count(r) AS request_count
        """;

        var res=await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();
        bool changed=res.Summary.Counters.ContainsUpdates;

        return changed;

    }

    public async Task<bool>RefuseFriendRequestAsync(string userId,string friendUserId){
        string cypherQuery="""
        MATCH (f:User {id: $friendUserId})-[r:REQUEST_TO_FOLLOW]->(u:User {id: $userId})
        DELETE r
        RETURN count(*) AS refuse_count
        """;
        var res=await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();

        bool changed=res.Summary.Counters.ContainsUpdates;

        return changed;
    }
    public async Task<bool>AcceptFriendRequestAsync(string userId,string friendUserId){

        string cypherQuery = """
            MATCH (f:User {id: $friendUserId})-[r:REQUEST_TO_FOLLOW]->(u:User {id: $userId})
            DELETE r
            MERGE (u)-[:FOLLOWS]->(f)
            MERGE (f)-[:FOLLOWS]->(u)
            RETURN count(*) AS acceptedCount
            """;
        var res = await _neo.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId, friendUserId })
            .ExecuteAsync();
        bool changed=res.Summary.Counters.ContainsUpdates;
        return changed;
    }
    public async Task<bool>UnfolowAFriend(string userId,string friendUserId){
        string cypherQuery="""
        MATCH (u:User {id: $userId})-[r:FOLLOWS]-(f:User {id: $friendUserId})
        DELETE r
        RETURN count(*) AS unfolowCount
        """;

        var res=await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();

        bool changed=res.Summary.Counters.ContainsUpdates;

        return changed;
    }

    public async Task<IReadOnlyList<FriendDTO>> GetFriendsAsync(string userId){
        string cypherQuery="""
        MATCH (me:User {id: $userId})-[:FOLLOWS]->(f:User)
        WHERE f.id <> me.id
        RETURN DISTINCT f.id AS id, f.username AS username
        ORDER BY username
        """;
        var res=await _neo.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId })
            .WithMap(record => new FriendDTO
            {
                Id = record["id"].As<string>(),
                Username = record["username"].As<string>()
            })
            .ExecuteAsync();
        return res.Result;
    }

    public async Task<IReadOnlyList<FriendDTO>> GetIncomingRequestsAsync(string userId){
        string cypherQuery="""
        MATCH (f:User)-[:REQUEST_TO_FOLLOW]->(me:User {id: $userId})
        RETURN DISTINCT f.id AS id, f.username AS username
        ORDER BY username
        """;
        var res=await _neo.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId })
            .WithMap(record => new FriendDTO
            {
                Id = record["id"].As<string>(),
                Username = record["username"].As<string>()
            })
            .ExecuteAsync();
        return res.Result;
    }

}
