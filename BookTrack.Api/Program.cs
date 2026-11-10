using Neo4j.Driver;
using StackExchange.Redis;
using DotNetEnv;

DotNetEnv.Env.TraversePath().Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 1. Register StackExchange.Redis Multiplexer as Singleton
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = DotNetEnv.Env.GetString("ConnectionStrings__Redis", "Variable not found");

    return ConnectionMultiplexer.Connect(configuration!);
});

// 2. Register Neo4j Driver as Singleton
builder.Services.AddSingleton<IDriver>(sp =>
{
    var uri = DotNetEnv.Env.GetString("ConnectionStrings__Neo4j", "Variable not found");
    var user = DotNetEnv.Env.GetString("Neo4jSettings__User", "Variable not found");
    var password = DotNetEnv.Env.GetString("Neo4jSettings__Password", "Variable not found");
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