using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication;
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
builder.Services.AddScoped<ILectureAdministrateurs>(fournisseur => fournisseur.GetRequiredService<ServiceLectureDashboard>());
builder.Services.Configure<OptionsApiAmorcage>(builder.Configuration.GetSection(OptionsApiAmorcage.Section));
builder.Services.AddHttpClient<ServiceRelaisAmorcage>();
builder.Services.Configure<OptionsApiDashboardAppareils>(builder.Configuration.GetSection(OptionsApiDashboardAppareils.Section));
builder.Services.AddHttpClient<ServiceRelaisValidationAppareil>();
builder.Services.Configure<OptionsApiDashboardEtablissements>(builder.Configuration.GetSection(OptionsApiDashboardEtablissements.Section));
builder.Services.AddHttpClient<ServiceRelaisSuspensionEtablissement>();
builder.Services.AddHttpClient<ServiceRelaisRecuperationAdministrateur>();
builder.Services.AddHttpClient<ServiceRelaisReferentielPays>();

// Brute-force sur la propre connexion du dashboard (Fix C de la revue finale) : même
// schéma de partitionnement par IP que l'amorçage de l'Api (GenieSoft.Api/Program.cs).
// Mot de passe, code de vérification et activation partagent ce plafond (10 essais/min/IP par défaut).
var limiteConnexion = builder.Configuration.GetValue("LimitationDebit:Connexion:PermitLimit", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("connexion", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limiteConnexion,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

builder.Services.AddSingleton<RegistreDoubleAuthentification>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Connexion";
        options.AccessDeniedPath = "/Connexion";
        options.Cookie.Name = "GenieSchool.Controle";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        // 30 minutes sans activité (14 jours par défaut auparavant) : la console qui peut suspendre des établissements ne reste pas ouverte.
        options.ExpireTimeSpan = DoubleAuthentification.DureeSession;
        options.SlidingExpiration = true;
        // Seule une session qui a passé la double authentification ouvre le dashboard ; celles d'avant (sans la revendication) sont fermées.
        options.Events.OnValidatePrincipal = async contexte =>
        {
            if (contexte.Principal?.HasClaim(c => c.Type == DoubleAuthentification.RevendicationVerifiee) != true)
            {
                contexte.RejectPrincipal();
                await contexte.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    })
    .AddCookie(DoubleAuthentification.SchemaEtapeDeux, options =>
    {
        options.LoginPath = "/Connexion";
        options.Cookie.Name = "GenieSchool.Controle.Etape2";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = DoubleAuthentification.DureeEtapeDeux;
        options.SlidingExpiration = false;
    });

builder.Services.AddAuthorization(options =>
{
    // Tout est protégé par défaut ; seule la page Connexion porte [AllowAnonymous].
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddRazorPages();

var app = builder.Build();

// AUDIT S1 et W18 : une clé ou un mot de passe de développement commité ne doit jamais servir ailleurs qu'en développement.
if (!app.Environment.IsDevelopment())
{
    string[] marqueursDeDev = ["developpement-uniquement", "a-changer-immediatement"];
    var cleDeDev = app.Configuration.AsEnumerable()
        .FirstOrDefault(kv => kv.Value is { } valeur && marqueursDeDev.Any(m => valeur.Contains(m, StringComparison.OrdinalIgnoreCase)));
    if (cleDeDev.Key is not null)
        throw new InvalidOperationException($"Le réglage {cleDeDev.Key} contient une clé de développement : démarrage refusé hors développement.");
}

// Render (et tout hébergement PaaS équivalent) termine le TLS sur son propre proxy
// avant d'atteindre ce conteneur : sans ça, RemoteIpAddress/le schéma vus par l'app
// seraient ceux du proxy pour TOUTES les requêtes — le partitionnement par IP du
// limiteur de débit sur /Connexion redeviendrait global (voir RAPPORT.md §84, point
// 10) et UseHttpsRedirection/UseHsts risqueraient une boucle de redirection. Vidées
// (KnownIPNetworks/KnownProxies) car ce conteneur n'est jamais atteignable autrement
// que par le proxy de l'hébergeur.
// "Relais:Nombre" (audit de sécurité d'avant le pilote, 2026-10-30, S-5) : chaque relais AJOUTE l'adresse qu'il voit à la fin de
// X-Forwarded-For, sans effacer ce que le visiteur y a écrit. Render en place trois (Cloudflare → répartiteur → relais local, relevé
// sur l'Api le 2026-10-28) : avec le réglage par défaut (un seul), l'adresse retenue était celle du répartiteur, la même pour tout le
// monde, et dix faux mots de passe par minute suffisaient à empêcher le support de se connecter. 3 dans appsettings.json, 0 en
// développement (aucun relais). Vérifiable sur Render : un échec de connexion journalise l'adresse retenue.
var nombreRelais = app.Configuration.GetValue("Relais:Nombre", 0);
if (nombreRelais < 0)
    throw new InvalidOperationException("Relais:Nombre ne peut pas être négatif.");
if (nombreRelais > 0)
{
    var optionsEntetesTransferees = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        ForwardLimit = nombreRelais,
    };
    optionsEntetesTransferees.KnownIPNetworks.Clear();
    optionsEntetesTransferees.KnownProxies.Clear();
    app.UseForwardedHeaders(optionsEntetesTransferees);
}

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
