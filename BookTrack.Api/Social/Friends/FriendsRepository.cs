namespace Friends;


using StackExchange.Redis;
using Neo4j.Driver;
using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver.Mapping;

public class BookRepository{
    private readonly IDatabase _redis;
    private readonly IDriver _neo;
    public BookRepository(IConnectionMultiplexer redis,IDriver neo){
        _redis=redis.GetDatabase();
        _neo=neo;
    }
}
