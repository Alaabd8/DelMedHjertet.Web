using DelMedHjertet.Infrastructure;
using DelMedHjertet.Infrastructure.ApiTokens;
using DelMedHjertet.Infrastructure.Data;
using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// A15-A17: API'et accepterer kun korte tokens, som Web har signeret med den hemmelige nøgle.
var signingKey = ApiTokenSettings.SigningKeyBytes(builder.Configuration[ApiTokenSettings.SigningKeyConfigName]);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // behold "sub" som "sub"
        options.TokenValidationParameters = new TokenValidationParameters // tokenets indhold valideres, så kun Web kan udstede gyldige tokens
        {
            ValidateIssuer = true,
            ValidIssuer = ApiTokenSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = ApiTokenSettings.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256], // afviser fx "alg": "none"
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role" // AD3: Web sætter "role": "Admin" i tokenet for admins
        };
    });
// AD3: første dør for admin. Handlerne tjekker rollen igen i databasen (AD4, AD5).
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", policy => policy.RequireAuthenticatedUser().RequireRole(Roles.Admin));

builder.Services.AddRegistrationInfrastructure(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection mangler."),
    builder.Configuration.GetValue("Identity:RequireConfirmedAccount", true));
builder.Services.AddListingInfrastructure();
builder.Services.AddReservationInfrastructure();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("registration", limiter =>
    {
        limiter.PermitLimit = 20;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
    // A10: højst 10 annoncer i timen pr. bruger. Brugeren kendes fra tokenets "sub".
    options.AddPolicy("create-listing", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    // RS12: højst 30 rettelser og sletninger af egne opslag i timen pr. bruger tilsammen. Egen kvote, så rettelser
    // ikke spiser af de 10 nye opslag i timen.
    options.AddPolicy("edit-listing", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    // RV9: højst 20 reservationsforsøg i timen pr. bruger (også mislykkede tæller). Brugeren kendes fra tokenets "sub".
    options.AddPolicy("reserve", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    // MS13: ændringer på Min side (fx navn), højst 20 i timen pr. bruger.
    options.AddPolicy("account", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    // AD15: højst 100 admin-kald i timen pr. admin, så en stjålet admin-konto ikke kan fjerne alt på kort tid.
    options.AddPolicy("admin", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    // R1: de åbne visninger (liste og detaljer) højst 300 kald i minuttet pr. IP, så API'et ikke kan hentes uden grænse
    // uden om Web. Web's kald kommer alle fra Web-serverens IP og deler derfor denne kvote, så den er sat højere end
    // Web's egen grænse på 60 pr. besøgende. Den rigtige løsning i drift er, at kun Web kan nå API'et.
    options.AddPolicy("public-read", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 300,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<DelMedHjertetDbContext>();
    await db.Database.MigrateAsync();
}

// RS15: en for stor forespørgsel ([RequestSizeLimit]) giver 413 og ikke 500. Fejlhåndteringen bruger undtagelsens egen
// statuskode, når det er en BadHttpRequestException. Alle andre fejl giver stadig 500 uden interne detaljer.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError
});
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
// Efter login-tjekket: rate limiting pr. bruger kræver, at brugeren er kendt, og kald uden token
// afvises med 401, før de bruger af nogens kvote.
app.UseRateLimiter();
app.MapControllers();
app.Run();
