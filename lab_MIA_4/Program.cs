using System.Text;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;
using RealEstateAgency.Auth;
using RealEstateAgency.Configuration;
using RealEstateAgency.Mapping;
using RealEstateAgency.Middleware;
using RealEstateAgency.Repositories;
using RealEstateAgency.Services;
using RealEstateAgency.Validators;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(Int32.Parse(port));
});

// Імена полів у MongoDB — camelCase (fullName, licenseNumber ...)
ConventionRegistry.Register("camelCase",
    new ConventionPack { new CamelCaseElementNameConvention() }, _ => true);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ---------------- MongoDB ----------------
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.BuildConnectionString()));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>()
      .GetDatabase(sp.GetRequiredService<IOptions<MongoDbSettings>>().Value.DatabaseName));

// ---------------- Dependency Injection ----------------
// Репозиторії (рівень доступу до даних)
builder.Services.AddSingleton<IRealtorRepository, RealtorRepository>();
builder.Services.AddSingleton<IListingRepository, ListingRepository>();
builder.Services.AddSingleton<IDealRepository, DealRepository>();
builder.Services.AddSingleton<IUserRepository, UserRepository>();

// Сервіси (рівень бізнес-логіки)
builder.Services.AddScoped<IRealtorService, RealtorService>();
builder.Services.AddScoped<IListingService, ListingService>();
builder.Services.AddScoped<IDealService, DealService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<ITokenService, TokenService>();

// AutoMapper (профіль мапінгу DTO <-> документи)
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<MappingProfile>());

// FluentValidation: усі валідатори зі збірки
builder.Services.AddValidatorsFromAssemblyContaining<SaveListingDtoValidator>();

// Глобальна обробка винятків
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// ---------------- JWT ----------------
// --- JWT begin ---
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();
// --- JWT end ---

// ---------------- Swagger (з підтримкою Bearer-токена) ----------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Real Estate Agency API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Вставте access-токен (слово Bearer додавати не потрібно)."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Real Estate Agency API v1");
    c.RoutePrefix = string.Empty;
    c.EnablePersistAuthorization();   // токен зберігається після оновлення сторінки
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Перевірка підключення до MongoDB Atlas + початкове створення адміністратора
try
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
    await db.RunCommandAsync((Command<BsonDocument>)"{ping:1}");
    app.Logger.LogInformation("Підключення до MongoDB Atlas успішне (база: {Db}).", db.DatabaseNamespace.DatabaseName);

    var seed = builder.Configuration.GetSection("AdminSeed");
    await scope.ServiceProvider.GetRequiredService<IAuthService>()
        .EnsureAdminAsync(seed["Username"]!, seed["Password"]!);
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Не вдалося підключитися до MongoDB Atlas. Перевірте пароль (User Secrets), Network Access (IP) в Atlas та інтернет-з'єднання.");
}

app.Run();
public partial class Program { }