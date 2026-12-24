namespace Recomendations;
using Books;
using User;
using StackExchange.Redis;
using Neo4j.Driver;
using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver.Mapping;

public class RecomendationsRepository{
    private readonly IDatabase _redis;
    private readonly IDriver _neo;

    public RecomendationsRepository(IConnectionMultiplexer connection, IDriver driver)
    {
        _neo = driver;
        _redis = connection.GetDatabase();
    }
    //fetching
    public async Task<IReadOnlyList<RecomendationsDTO>> booksThatMyFriendsAreLookingtopN(string userId,int N){
        string cypherQuery="""
        MATCH (me:User {id: $userId})-[:FOLLOWS]->(friend:User)
        MATCH (friend)-[activity:WANTS_TO_READ|STARTED_READING|HAS_READ]->(book:Book)

        RETURN
            friend.id AS friendId,
            friend.username AS username,
            book.id AS bookId,
            book.title AS bookTitle,
            type(activity) AS activityType,
            activity.createdAt AS createdAt

        ORDER BY activity.createdAt DESC
        LIMIT $limit
        """;//ovaj query vraca friends activiti
        var result = await _neo.ExecutableQuery(cypherQuery)
            .WithParameters(new { userId, limit = N })
            .WithMap(record => new RecomendationsDTO
            {
                FriendId = record["friendId"].As<string?>(),
                Username = record["username"].As<string?>(),
                BookId = record["bookId"].As<string?>(),
                BookTitle = record["bookTitle"].As<string?>(),
                ActivityType = record["activityType"].As<string?>(),
                CreatedAt = record["createdAt"].As<ZonedDateTime?>()?.ToDateTimeOffset()
            }).ExecuteAsync();
        IReadOnlyList<RecomendationsDTO> recommendations =result.Result;
        return recommendations;
    }

}
