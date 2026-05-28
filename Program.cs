using System.Text;
using IdentitySystem.Data;
using IdentitySystem.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// BUG 7: Port is hardcoded to 5000 instead of reading from ASPNETCORE_URLS.
// The evaluator sets ASPNETCORE_URLS=http://+:8080 and probes port 8080,
// but the app binds to 5000 — all requests time out.
builder.WebHost.UseUrls("http://+:5000");

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=identity.db"));

var jwtKey = builder.Configuration["Jwt:Key"] ?? "super-secret-key-for-identity-system-2024-enterprise";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "IdentitySystem";

// BUG 8: Validation audience is "WrongAudience" but tokens are minted for
// "IdentitySystemClients" — every token validation fails with 401,
// making /me and /roles unreachable even if Bug 2 were fixed.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = "WrongAudience", // <-- should be "IdentitySystemClients"
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsync("{\"error\":\"Unauthorized.\"}");
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuditService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
