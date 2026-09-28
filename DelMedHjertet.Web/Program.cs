using DelMedHjertet.Infrastructure;
using DelMedHjertet.Infrastructure.ApiTokens;
using DelMedHjertet.Web.ApiTokens;
using DelMedHjertet.Web.Listings;
using DelMedHjertet.Web.Users;
using DelMedHjertet.Web.Components;
using DelMedHjertet.Web.Components.Account;
using DelMedHjertet.Infrastructure.Data;
using DelMedHjertet.Infrastructure.Users;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = false;
    options.LoginPath = "/Account/Login";
});

// Login attempts: at most 10 per minute per IP address.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("For mange loginforsøg. Vent et minut og prøv igen.", cancellationToken);
    };
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var isLoginAttempt = HttpMethods.IsPost(context.Request.Method)
            && context.Request.Path.StartsWithSegments("/Account/Login", StringComparison.OrdinalIgnoreCase);
        if (!isLoginAttempt)
            return RateLimitPartition.GetNoLimiter("other");

        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddRegistrationInfrastructure(connectionString,
    builder.Configuration.GetValue("Identity:RequireConfirmedAccount", true));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
var apiBaseUrl = new Uri(builder.Configuration["Api:BaseUrl"]
    ?? throw new InvalidOperationException("Api:BaseUrl mangler."));
builder.Services.AddHttpClient<RegistrationApiClient>(client => client.BaseAddress = apiBaseUrl);

// A16-A17: Web laver korte tokens til API'et. Uden gyldig nøgle i user secrets starter Web ikke.
var apiTokenKey = ApiTokenSettings.SigningKeyBytes(builder.Configuration[ApiTokenSettings.SigningKeyConfigName]);
builder.Services.AddSingleton(new ApiTokenIssuer(apiTokenKey, TimeProvider.System));
builder.Services.AddHttpClient<ListingApiClient>(client => client.BaseAddress = apiBaseUrl);

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRateLimiter();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();
