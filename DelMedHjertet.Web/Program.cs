using DelMedHjertet.Infrastructure;
using DelMedHjertet.Infrastructure.ApiTokens;
using DelMedHjertet.Web.Admin;
using DelMedHjertet.Web.ApiTokens;
using Microsoft.AspNetCore.Authentication;
using DelMedHjertet.Web.Listings;
using DelMedHjertet.Web.Reservations;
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

    // AD13: en admin-session holder højst 1 time fra login. Login-tidspunktet gemmes i cookien første gang, fordi
    // IssuedUtc nulstilles, hver gang sikkerhedsstemplet tjekkes. Stempel-tjekket (G5, P2) skal stadig køre først.
    var stampCheck = options.Events.OnValidatePrincipal;
    var adminMaxAge = AdminSession.MaxAge(builder.Configuration.GetValue<int?>("Admin:MaxSessionMinutes"));
    options.Events.OnSigningIn = context =>
    {
        context.Properties.Items.TryAdd(AdminSession.SignedInKey, DateTimeOffset.UtcNow.ToString("O"));
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        await stampCheck(context);
        if (context.Principal is not null && AdminSession.IsExpired(context.Principal, context.Properties,
                DateTimeOffset.UtcNow, adminMaxAge))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

// ZAP Z2: antiforgery-cookien sendes kun over HTTPS, ligesom login-cookien. Standarden kræver ikke Secure.
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.Always);

// Rate limiting pr. IP-adresse i Web, fordi API'et kun ser Web-serverens IP:
// login-forsøg højst 10 i minuttet (L5), listerne "Gives væk" og "Søges" højst 60 i minuttet tilsammen (GV9, SL6),
// og formularerne på Min side højst 10 i minuttet (MS13), så den nuværende adgangskode ikke kan gættes.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var message = IsListPage(context.HttpContext.Request)
            ? "For mange visninger på kort tid. Vent et minut og prøv igen."
            : IsAdminForm(context.HttpContext.Request)
                ? "For mange admin-handlinger på kort tid. Vent et minut og prøv igen."
            : IsAccountForm(context.HttpContext.Request)
                ? "For mange forsøg på Min side. Vent et minut og prøv igen."
                : "For mange loginforsøg. Vent et minut og prøv igen.";
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(message, cancellationToken);
    };
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var isLoginAttempt = HttpMethods.IsPost(context.Request.Method)
            && context.Request.Path.StartsWithSegments("/Account/Login", StringComparison.OrdinalIgnoreCase);

        if (isLoginAttempt)
            return FixedWindowPerMinute($"login:{ip}", 10);
        if (IsListPage(context.Request))
            return FixedWindowPerMinute($"list:{ip}", 60);
        // AD15: admin-formularerne deler kvoten med Min side.
        if (IsAccountForm(context.Request) || IsAdminForm(context.Request))
            return FixedWindowPerMinute($"account:{ip}", 10);
        return RateLimitPartition.GetNoLimiter("other");
    });

    // Alle formularer under Min side: navn, adgangskode og slet konto (MS13).
    static bool IsAccountForm(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        && request.Path.StartsWithSegments("/Account/Manage", StringComparison.OrdinalIgnoreCase);

    // Fjern opslag og slet bruger (AD15).
    static bool IsAdminForm(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        && request.Path.StartsWithSegments("/admin", StringComparison.OrdinalIgnoreCase);

    // Begge lister deler kvoten "list:{ip}", så man ikke kan fordoble ved at skifte mellem dem (SL6, beslutning 2).
    static bool IsListPage(HttpRequest request) =>
        HttpMethods.IsGet(request.Method)
        && (request.Path.StartsWithSegments("/gives-vaek", StringComparison.OrdinalIgnoreCase)
            || request.Path.StartsWithSegments("/soeges", StringComparison.OrdinalIgnoreCase));

    static RateLimitPartition<string> FixedWindowPerMinute(string key, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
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
builder.Services.AddHttpClient<MeApiClient>(client => client.BaseAddress = apiBaseUrl);
builder.Services.AddHttpClient<ReservationApiClient>(client => client.BaseAddress = apiBaseUrl);
builder.Services.AddHttpClient<AdminApiClient>(client => client.BaseAddress = apiBaseUrl);

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();

// AD17, AD18: listen med admins' konto-id'er læses kun her (user secrets under udvikling, Key Vault eller
// miljøvariabler i produktion) og gives videre. Listen bestemmer alt: på listen giver rollen, ikke på listen fjerner
// den. Q1: id'er og ikke e-mails, fordi e-mails ikke bekræftes.
await using (var scope = app.Services.CreateAsyncScope())
{
    var adminUserIds = builder.Configuration.GetSection("Admin:UserIds").Get<string[]>() ?? [];
    await scope.ServiceProvider.GetRequiredService<AdminRoleSync>().SyncAsync(adminUserIds);
}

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
// ZAP Z3: browseren må ikke gætte indholdstypen (MIME-sniffing). Gælder alle svar, også filer og fejlsider.
// ZAP Z1: CSP tillader kun egne filer, ingen inline-scripts eller -styles. Dybdeforsvar mod XSS. data: er til
// Bootstraps ikoner. Derfor er der ingen <ImportMap /> i App.razor og ingen style="" i siderne.
app.Use((context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.ContentSecurityPolicy =
        "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; " +
        "frame-ancestors 'self'";
    return next(context);
});
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseRateLimiter();

app.UseAntiforgery();

app.MapStaticAssets();
// Blazor's egen CSP-header (kun frame-ancestors) slås fra, fordi vores CSP ovenfor allerede har frame-ancestors 'self'.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode(options => options.ContentSecurityFrameAncestorsPolicy = null);

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();
