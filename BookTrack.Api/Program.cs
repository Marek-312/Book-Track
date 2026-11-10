using Neo4j.Driver;
using StackExchange.Redis;
using DotNetEnv;

Env.Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 1. Register StackExchange.Redis Multiplexer as Singleton
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = builder.Configuration.GetConnectionString("Redis");
    return ConnectionMultiplexer.Connect(configuration!);
});

// 2. Register Neo4j Driver as Singleton
builder.Services.AddSingleton<IDriver>(sp =>
{
    var uri = builder.Configuration.GetConnectionString("Neo4j");
    var user = builder.Configuration["Neo4jSettings:User"];
    var password = builder.Configuration["Neo4jSettings:Password"];
    return GraphDatabase.Driver(uri, AuthTokens.Basic(user, password));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();