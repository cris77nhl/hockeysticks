// ----------------------------------------------------------------------------------
// ARCHIVO: Program.cs
// DESCRIPCIÓN: Punto de entrada de la aplicación Backend.
// 1. Configura la Inyección de Dependencias (Database, Repositorios).
// 2. Configura la Autenticación JWT.
// 3. Activa Swagger y los WebSockets para el protocolo MCP.
// ----------------------------------------------------------------------------------
using HockeySticksBackend.Models;
using HockeySticksBackend.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "HockeySticks API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            new string[] { }
        }
    });
});

// Configuration
var connectionString = builder.Configuration.GetConnectionString("MySql");
var useDatabase = builder.Configuration.GetValue<bool>("PersistenceSettings:UseDatabase");

// Persistence Layer
if (useDatabase)
{
    builder.Services.AddScoped<IHockeyStickRepository>(provider => new MySqlHockeyStickRepository(connectionString!));
    builder.Services.AddScoped<IUserRepository>(provider => new MySqlUserRepository(builder.Configuration));
}
else
{
    builder.Services.AddSingleton<IHockeyStickRepository>(provider =>
    {
        var repo = new InMemoryHockeyStickRepository();
        // Seed with mock data since we don't have a CSV
        var mockData = new List<HockeyStick>
        {
            new HockeyStick { Id = 1, Brand = "Bauer", Model = "Vapor HyperLite", Price = 299.99m, Flex = 87, Curve = "P92", Hand = "Left" },
            new HockeyStick { Id = 2, Brand = "CCM", Model = "Ribcor Trigger 6", Price = 279.99m, Flex = 75, Curve = "P29", Hand = "Right" },
            new HockeyStick { Id = 3, Brand = "Warrior", Model = "Alpha LX Pro", Price = 289.99m, Flex = 85, Curve = "W03", Hand = "Left" }
        };
        repo.AddRangeAsync(mockData).Wait();
        return repo;
    });
}

// MCP Services
builder.Services.AddScoped<HockeySticksBackend.Mcp.McpServerService>();

// JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
// if (app.Environment.IsDevelopment()) // Commented out to allow Swagger in Production for demo
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseWebSockets();
app.UseMiddleware<HockeySticksBackend.Mcp.McpWebSocketMiddleware>();

app.MapControllers();

app.Run();
