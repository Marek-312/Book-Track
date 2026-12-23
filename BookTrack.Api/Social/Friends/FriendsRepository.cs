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
    public async Task<bool>FolowAFriend(string userId,string friendUserId){
        string cypherQuery="""
        MATCH(u:User{id:$userId}),
        MATCH(f:User{id:$friendUserId}),
        MERGE (u)-[:FOLOWS]->(f)

        """;
        await _neo.ExecutableQuery(cypherQuery).WithParameters(new {userId,friendUserId}).ExecuteAsync();
        return false;

    }


}
