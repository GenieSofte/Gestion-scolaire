using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;

// Petit outil intégré pour générer le hachage à coller dans CompteAdmin:MotDePasseHache
// (jamais stocker le mot de passe en clair) : `dotnet run -- hacher-mot-de-passe <motdepasse>`.
if (args.Length == 2 && args[0] == "hacher-mot-de-passe")
{
    var hacheur = new PasswordHasher<object>();
    Console.WriteLine(hacheur.HashPassword(null!, args[1]));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<OptionsCompteAdmin>(
    builder.Configuration.GetSection(OptionsCompteAdmin.Section));
builder.Services.AddScoped<ServiceLectureDashboard>();
builder.Services.Configure<OptionsApiAmorcage>(builder.Configuration.GetSection(OptionsApiAmorcage.Section));
builder.Services.AddHttpClient<ServiceRelaisAmorcage>();
builder.Services.Configure<OptionsApiDashboardAppareils>(builder.Configuration.GetSection(OptionsApiDashboardAppareils.Section));
builder.Services.AddHttpClient<ServiceRelaisValidationAppareil>();
builder.Services.Configure<OptionsApiDashboardEtablissements>(builder.Configuration.GetSection(OptionsApiDashboardEtablissements.Section));
builder.Services.AddHttpClient<ServiceRelaisSuspensionEtablissement>();

// Brute-force sur la propre connexion du dashboard (Fix C de la revue finale) : même
// schéma de partitionnement par IP que l'amorçage de l'Api (GenieSoft.Api/Program.cs).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("connexion", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Connexion";
        options.AccessDeniedPath = "/Connexion";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });

builder.Services.AddAuthorization(options =>
{
    // Tout est protégé par défaut ; seule la page Connexion porte [AllowAnonymous].
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddRazorPages();

var app = builder.Build();

// Render (et tout hébergement PaaS équivalent) termine le TLS sur son propre proxy
// avant d'atteindre ce conteneur : sans ça, RemoteIpAddress/le schéma vus par l'app
// seraient ceux du proxy pour TOUTES les requêtes — le partitionnement par IP du
// limiteur de débit sur /Connexion redeviendrait global (voir RAPPORT.md §84, point
// 10) et UseHttpsRedirection/UseHsts risqueraient une boucle de redirection. Vidées
// (KnownIPNetworks/KnownProxies) car ce conteneur n'est jamais atteignable autrement
// que par le proxy de l'hébergeur — il n'y a pas de second saut à distinguer ici.
var optionsEntetesTransferees = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
};
optionsEntetesTransferees.KnownIPNetworks.Clear();
optionsEntetesTransferees.KnownProxies.Clear();
app.UseForwardedHeaders(optionsEntetesTransferees);

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapRazorPages();

app.Run();

/// <summary>Point d'entrée exposé en classe partielle pour WebApplicationFactory dans les tests.</summary>
public partial class Program
{
}
