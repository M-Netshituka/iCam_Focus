using System;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Security;
using TAD.API.Services;

// NOTE: ImplicitUsings is turned off in TAD.API.csproj (kept off
// deliberately, matching the explicit-using style of every other file in
// this project), so every namespace used below is listed above rather
// than relying on the SDK's auto-generated GlobalUsings.g.cs file.

// CHANGED FOR .NET CORE: this single file replaces three files from the
// .NET Framework version - Startup.cs (OWIN pipeline configuration),
// Global.asax/Global.asax.cs (IIS entry point), and App_Start/WebApiConfig.cs
// (route/formatter setup). ASP.NET Core's "minimal hosting model" combines
// all of that into one Program.cs with no separate Startup class required.

var builder = WebApplication.CreateBuilder(args);

// ---- Services (equivalent to the old Startup.Configuration/WebApiConfig.Register) ----

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // CHANGED FOR .NET CORE: camelCase JSON is the default behaviour
        // for System.Text.Json in ASP.NET Core, so this line is only here
        // to make that explicit (the Framework version had to opt into
        // camelCase manually via a CamelCasePropertyNamesContractResolver).
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        // Avoids a "possible object cycle" serialization error caused by
        // Camera <-> ICamSerialComponents navigation properties.
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddDbContext<TadDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("TadDb")));

builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<TokenService>();

// ---- Authentication (equivalent to the old OAuthAuthorizationServerOptions/Provider) ----
var jwtKey = builder.Configuration["Jwt:Key"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();

// ADDED: Swagger/OpenAPI - not present in the .NET Framework version. Lets
// every endpoint be browsed and called interactively at /swagger, which is
// especially useful for a first test run without needing Postman.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Paste only the token here (Swagger adds the 'Bearer ' prefix automatically)."
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            System.Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ---- Middleware pipeline ----

// ADDED: serves the static UI in wwwroot/ (index.html login page, app.html
// shell, css/js). UseDefaultFiles must come before UseStaticFiles so that
// requesting "/" resolves to wwwroot/index.html. Placed before
// UseAuthentication/UseAuthorization deliberately - the login page itself
// has to be reachable by someone who doesn't have a token yet. This does
// NOT weaken API security: /api/* endpoints are still independently
// guarded by [Authorize] regardless of what's served from wwwroot.
app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication(); // must run before UseAuthorization
app.UseAuthorization();
app.MapControllers();

// ADDED: convenience seeding, not present in the Framework version. That
// version required a manual SQL insert (with a hand-generated password
// hash) before the API could be used at all. This creates one Admin
// account automatically on first run - IF the database and its tables
// already exist (Database/CreateDatabase.sql must still be run first) AND
// no users exist yet. Wrapped in try/catch so a fresh database that
// hasn't had CreateDatabase.sql run against it yet doesn't crash startup;
// it just prints a reminder instead.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TadDbContext>();
    try
    {
        if (!db.Users.Any())
        {
            PasswordHasher.CreateHash("ChangeMe123!", out var hash, out var salt);
            db.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = hash,
                PasswordSalt = salt,
                Name = "System",
                Surname = "Administrator",
                TmtEmail = "admin@tmt.local",
                PermissionLevel = Roles.Admin,
                IsActive = true
            });
            db.SaveChanges();
            Console.WriteLine("Seeded default admin account -> username: admin / password: ChangeMe123! (change this immediately).");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Admin seeding skipped - has Database/CreateDatabase.sql been run against this database yet? ({ex.Message})");
    }
}

app.Run();
