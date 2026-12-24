using System.Globalization;
using System.Text;
using DotNetEnv;
using Books;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Neo4j.Driver;
using StackExchange.Redis;
using Auth;
using User;
using Friends;
using Recomendations;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

Env.TraversePath().Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.IncludeFields = true);
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

// 1. Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var configuration = Env.GetString("ConnectionStrings__Redis", "Variable not found");
    return ConnectionMultiplexer.Connect(configuration!);
});

// 2. Neo4j
builder.Services.AddSingleton<IDriver>(sp =>
{
    var uri = Env.GetString("ConnectionStrings__Neo4j", "Variable not found");
    var user = Env.GetString("Neo4jSettings__User", "Variable not found");
    var password = Env.GetString("Neo4jSettings__Password", "Variable not found");
    return GraphDatabase.Driver(uri, AuthTokens.Basic(user, password));
});

// 3. Your app services (needed so AuthService can be injected into controllers)
builder.Services.AddSingleton<UserRepository>();
builder.Services.AddScoped<PasswordService>(); // <-- Make sure this is registered too
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<BookRepository>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<FriendsRepository>();
builder.Services.AddScoped<FriendsService>();
builder.Services.AddScoped<RecomendationsRepository>();
builder.Services.AddScoped<RecomendationsService>();
// 4. JWT validation
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is missing from configuration");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options=>{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
       {
           Name = "Authorization",
           Type = SecuritySchemeType.Http,
           Scheme = "bearer",
           BearerFormat = "JWT",
           In = ParameterLocation.Header,
           Description = "Paste only the token. Swagger adds the 'Bearer ' prefix."
       });

       options.AddSecurityRequirement(new OpenApiSecurityRequirement
       {
           {
               new OpenApiSecurityScheme
               {
                   Reference = new OpenApiReference
                   {
                       Type = ReferenceType.SecurityScheme,
                       Id = "Bearer"
                   }
               },
               Array.Empty<string>()
           }
       });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();   // must come before UseAuthorization
app.UseAuthorization();
app.MapControllers();

app.Run();
