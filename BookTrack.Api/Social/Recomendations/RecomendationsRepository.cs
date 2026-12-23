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
}
