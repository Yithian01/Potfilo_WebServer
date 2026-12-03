using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Potfilo.Tcp;
using Potfilo.Web.Data;
using Potfilo.Web.Models.Auth;

var builder = WebApplication.CreateBuilder(args);
var dbPath = Path.GetFullPath(builder.Configuration["DatabasePath"] ?? "data/game_results.db",
                              builder.Environment.ContentRootPath);
var gameDbPath = Path.GetFullPath(builder.Configuration["GameDatabasePath"]
    ?? Path.Combine(Path.GetDirectoryName(dbPath)!, "game.db"), builder.Environment.ContentRootPath);
if (string.Equals(dbPath, gameDbPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
    throw new InvalidOperationException("DatabasePath and GameDatabasePath must refer to separate files.");

Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
Directory.CreateDirectory(Path.GetDirectoryName(gameDbPath)!);
var connection = new SqliteConnectionStringBuilder { DataSource = dbPath };
var gameConnection = new SqliteConnectionStringBuilder { DataSource = gameDbPath, ForeignKeys = true };
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection.ToString()));
builder.Services.AddDbContext<GameDbContext>(options => options.UseSqlite(gameConnection.ToString()));
builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(options => options.BearerTokenExpiration = TimeSpan.FromMinutes(30));
var adminAccountIds = builder.Configuration.GetSection("Admin:AccountIds").Get<Guid[]>() ?? [];
var activeAccountPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .RequireAssertion(async context =>
    {
        if (context.Resource is not HttpContext http ||
            !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return false;

        var db = http.RequestServices.GetRequiredService<GameDbContext>();
        return await db.Accounts.AnyAsync(row => row.AccountId == accountId && row.IsEnabled && row.DeletedAt == null,
            http.RequestAborted);
    })
    .Build();
builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(activeAccountPolicy)
    .AddPolicy("AdminOnly", policy => policy
        .Combine(activeAccountPolicy)
        .RequireAssertion(context =>
            Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
            && adminAccountIds.Contains(accountId)));
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
            new UnprocessableEntityObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status422UnprocessableEntity,
            });
    });
builder.Services.AddProblemDetails();
builder.Services.AddSwaggerGen();
builder.Services.AddHostedService<TcpGameServer>();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreatedAsync();
    var gameDb = scope.ServiceProvider.GetRequiredService<GameDbContext>();
    await gameDb.InitializeAsync();
    await CharacterSchemaUpgrade.RemoveAppearanceAsync(gameDb);
    await ItemCatalogSeeder.SeedAsync(gameDb);
    await AffixCatalogSeeder.SeedAsync(gameDb);
}

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapGet("/", () => Results.Text("웹서버 실행중", "text/plain; charset=utf-8"));
app.MapGet("/api/v1/health/live", () => Results.Ok(new { status = "ok" }));
app.MapControllers();
await app.RunAsync();
