using GenieSoft.Api.Middleware;
using GenieSoft.Api.Services;
using GenieSoft.Application;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Infrastructure;
using GenieSoft.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<GenieSoft.Api.Controllers.AmorcageOptions>(
    builder.Configuration.GetSection(GenieSoft.Api.Controllers.AmorcageOptions.Section));
builder.Services.Configure<GenieSoft.Api.Controllers.DashboardAppareilsOptions>(
    builder.Configuration.GetSection(GenieSoft.Api.Controllers.DashboardAppareilsOptions.Section));
builder.Services.Configure<GenieSoft.Api.Controllers.DashboardEtablissementsOptions>(
    builder.Configuration.GetSection(GenieSoft.Api.Controllers.DashboardEtablissementsOptions.Section));

var limitationSynchronisationPermitLimit = builder.Configuration.GetValue("LimitationDebit:Synchronisation:PermitLimit", 600);
// Travail 10e : plafond général par minute (toutes routes).
var limitationGlobalePermitLimit = builder.Configuration.GetValue("LimitationDebit:Global:PermitLimit", 600);
var limitationAmorcagePermitLimit = builder.Configuration.GetValue("LimitationDebit:Amorcage:PermitLimit", 5);
var limitationAmorcageFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:Amorcage:FenetreMinutes", 10);

// Connexion : tout le personnel d'une école sort souvent par UNE seule adresse IP (même box) et se connecte à la même heure,
// d'où un plafond large ; il borne l'essai de mots de passe en masse sur de nombreux comptes, que le verrouillage PAR COMPTE ne voit pas.
// Rattachement d'un poste par code (2026-10-28) : porte anonyme — une école qui installe ses postes en fait quelques-uns, jamais des centaines ;
// la limite rend l'essai au hasard des codes (environ mille milliards) sans espoir.
var limitationRattachementPermitLimit = builder.Configuration.GetValue("LimitationDebit:Rattachement:PermitLimit", 10);
var limitationRattachementFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:Rattachement:FenetreMinutes", 10);
var limitationConnexionPermitLimit = builder.Configuration.GetValue("LimitationDebit:Connexion:PermitLimit", 30);
var limitationConnexionFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:Connexion:FenetreMinutes", 5);

var limitationDashboardAppareilsPermitLimit = builder.Configuration.GetValue("LimitationDebit:DashboardAppareils:PermitLimit", 20);
var limitationDashboardAppareilsFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:DashboardAppareils:FenetreMinutes", 10);

var limitationDashboardEtablissementsPermitLimit = builder.Configuration.GetValue("LimitationDebit:DashboardEtablissements:PermitLimit", 20);
var limitationDashboardEtablissementsFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:DashboardEtablissements:FenetreMinutes", 10);

// Page publique de vérification d'une carte scolaire (RAPPORT.md §232) : les téléphones d'un même opérateur sortent souvent par une
// seule adresse, d'où un plafond large ; il suffit à rendre l'essai des codes au hasard sans espoir.
var limitationVerificationCartePermitLimit = builder.Configuration.GetValue("LimitationDebit:VerificationCarte:PermitLimit", 60);
var limitationVerificationCarteFenetreMinutes = builder.Configuration.GetValue("LimitationDebit:VerificationCarte:FenetreMinutes", 1);

// Adresse réelle de l'appelant derrière le relais de l'hébergeur (audit de sécurité du 2026-10-28, étape 4). Sans cela, toutes les
// requêtes arrivent de l'adresse du relais et chaque limite ci-dessous est commune à toutes les écoles : 30 fausses connexions
// bloquaient la connexion de tout le monde. "Relais:Nombre" = nombre de relais de confiance devant le serveur : 3 sur Render, relevé
// sur le serveur réel avec GET api/diagnostic/adresse (Cloudflare → répartiteur de Render → relais local du conteneur) ; 0 sans relais,
// en développement. À revérifier avec cette route à chaque changement d'hébergement. Chaque relais AJOUTE l'adresse qu'il voit à la fin de
// X-Forwarded-For sans effacer ce que le visiteur y a écrit : seules les "Relais:Nombre" dernières entrées sont fiables, d'où
// ForwardLimit. Les adresses des relais de l'hébergeur ne sont pas connues à l'avance (KnownProxies vidés) : un serveur joignable
// sans passer par le relais doit donc garder 0, sinon un appelant direct choisirait librement son adresse.
var nombreRelais = builder.Configuration.GetValue("Relais:Nombre", 0);
if (nombreRelais < 0)
    throw new InvalidOperationException("Relais:Nombre ne peut pas être négatif.");
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    options.ForwardLimit = nombreRelais;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Travail 10e : 1 Mo par requête par défaut (Kestrel acceptait 30 Mo). Les routes qui reçoivent plus le disent elles-mêmes :
// synchronisation 16 Mo (photos et visuels, le poste découpe ses envois à ~4 Mo), documents d'un enseignant 10 Mo.
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1 * 1024 * 1024);

builder.Services.AddRateLimiter(options =>
{
    // Par défaut, le middleware de limitation de débit ASP.NET Core rejette
    // avec 503 Service Unavailable ; on veut explicitement 429 Too Many
    // Requests (contrat documenté sur AmorcageController.AmorcerEtablissement).
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Travail 10f : chaque refus est tracé (adresse, route, compte) pour repérer un robot ; jamais le corps ni le jeton.
    options.OnRejected = async (contexte, ct) =>
    {
        contexte.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Securite.LimitationDebit").LogWarning(
            "Requête refusée (trop de demandes) : {Methode} {Route} depuis {Adresse}, compte {Compte}",
            contexte.HttpContext.Request.Method, contexte.HttpContext.Request.Path.Value,
            contexte.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnue", contexte.HttpContext.User.FindFirst("sub")?.Value ?? "anonyme");
        // La vérification d'une carte s'ouvre sur un téléphone : une page lisible plutôt qu'une page blanche.
        if (contexte.HttpContext.Request.Path.StartsWithSegments("/c"))
        {
            contexte.HttpContext.Response.ContentType = "text/html; charset=utf-8";
            await contexte.HttpContext.Response.WriteAsync(GenieSoft.Api.Services.PageVerificationCarte.Indisponible(), ct);
        }
    };

    // Travail 10e : plafond général sur TOUTES les routes (en plus des politiques ci-dessous), par compte connecté sinon par adresse.
    // Large (une saisie normale n'en approche jamais) : il arrête un robot qui martèle, pas un utilisateur.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.User.FindFirst("sub")?.Value ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = limitationGlobalePermitLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

    // Partitionné par IP cliente plutôt qu'un AddFixedWindowLimiter global : sinon 5
    // requêtes depuis N'IMPORTE QUELLE IP (y compris une clé invalide/absente)
    // épuisent le budget pour TOUT LE MONDE, y compris l'opérateur légitime, pour le
    // reste de la fenêtre (constat de la revue finale de branche).
    options.AddPolicy("amorcage", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationAmorcagePermitLimit,
            Window = TimeSpan.FromMinutes(limitationAmorcageFenetreMinutes),
            QueueLimit = 0,
        }));

    options.AddPolicy("rattachement", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationRattachementPermitLimit,
            Window = TimeSpan.FromMinutes(limitationRattachementFenetreMinutes),
            QueueLimit = 0,
        }));

    options.AddPolicy("connexion", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationConnexionPermitLimit,
            Window = TimeSpan.FromMinutes(limitationConnexionFenetreMinutes),
            QueueLimit = 0,
        }));

    // AUDIT Y9 : push et pull, par compte (repli sur l'adresse). Large : un premier tirage d'une grande école enchaîne des centaines de pages.
    options.AddPolicy("synchronisation", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? httpContext.User.FindFirst("sub")?.Value
            ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationSynchronisationPermitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));

    options.AddPolicy("dashboard-appareils", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationDashboardAppareilsPermitLimit,
            Window = TimeSpan.FromMinutes(limitationDashboardAppareilsFenetreMinutes),
            QueueLimit = 0,
        }));

    options.AddPolicy("dashboard-etablissements", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationDashboardEtablissementsPermitLimit,
            Window = TimeSpan.FromMinutes(limitationDashboardEtablissementsFenetreMinutes),
            QueueLimit = 0,
        }));

    options.AddPolicy("verification-carte", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limitationVerificationCartePermitLimit,
            Window = TimeSpan.FromMinutes(limitationVerificationCarteFenetreMinutes),
            QueueLimit = 0,
        }));
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddHostedService<GenieSoft.Api.Services.AttributionClesVerificationCartes>();
builder.Services.AddHostedService<GenieSoft.Api.Services.AttributionCodesRattachement>();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.CleSecrete))
    throw new InvalidOperationException("Jwt:CleSecrete manquant dans la configuration.");
if (jwtOptions.CleSecrete.Length < 32)
    throw new InvalidOperationException("Jwt:CleSecrete doit faire au moins 32 caractères (HMAC-SHA256).");
// Audit S3 : les clés de développement sont publiques (dans git) : hors développement, on refuse de démarrer avec l'une d'elles.
if (!builder.Environment.IsDevelopment() && GenieSoft.Api.Services.GardeClesDeveloppement.Trouver(builder.Configuration) is { Count: > 0 } clesDev)
    throw new InvalidOperationException(
        $"Clés de développement utilisées hors développement : {string.Join(", ", clesDev)}. Générez de nouvelles clés (openssl rand -base64 48) pour ce serveur.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Emetteur,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.CleSecrete)),
            // AUDIT Z13 : un seul algorithme accepté (celui qui signe), et 30 s de tolérance d'horloge au lieu de 5 min.
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        options.Events = new JwtBearerEvents { OnTokenValidated = ValidationTamponSecurite.VerifierAsync };
    });

// Fermée par défaut : une action ou une route ajoutée sans attribut exige quand même un utilisateur connecté. Les portes
// anonymes portent [AllowAnonymous] et sont listées dans ProtectionParDefautTests (une nouvelle fait échouer ce test).
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddHealthChecks()
    .AddCheck<GenieSoft.Api.Services.SanteBaseDeDonnees>("base")
    .AddCheck<GenieSoft.Api.Services.SanteDisque>("disque");
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GénieSchool API",
        Version = "v1",
        Description = "Api backend du logiciel de gestion scolaire GénieSchool."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Jeton JWT obtenu via POST /api/auth/login (sans le préfixe \"Bearer \")."
    });

    // Microsoft.OpenApi 2.x / Swashbuckle 10.x (RAPPORT.md §38, unification
    // net10) : la clé de OpenApiSecurityRequirement est désormais une
    // OpenApiSecuritySchemeReference (plus un OpenApiSecurityScheme muni
    // d'un Reference — plus besoin de ReferenceType/OpenApiReference, le
    // constructeur prend l'id directement), et AddSecurityRequirement
    // attend une fabrique Func<OpenApiDocument, OpenApiSecurityRequirement>
    // plutôt qu'un objet déjà construit (résolution tardive contre le
    // document hôte).
    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", doc), [] }
    });

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);
});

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

// Audit Z6 : signaler au démarrage une clé du dashboard trop courte pour résister à une recherche exhaustive.
{
    var optionsEtablissements = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<GenieSoft.Api.Controllers.DashboardEtablissementsOptions>>().Value;
    foreach (var capacite in Enum.GetValues<GenieSoft.Api.Controllers.CapaciteDashboard>())
    {
        var cle = optionsEtablissements.CleEffective(capacite);
        if (cle.Length is > 0 and < 32)
            app.Logger.LogWarning("Clé du dashboard pour {Capacite} trop courte ({Longueur} caractères, 32 minimum conseillés)", capacite, cle.Length);
    }
}

if (app.Environment.IsDevelopment())
{
        // Dans Program.cs, à l'endroit où tu configures Swagger
    app.UseSwagger(options =>
    {
        options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
    });
    app.UseSwaggerUI();
}

// En premier : tout ce qui suit (limite de débit, journaux) voit l'adresse réelle de l'appelant.
if (nombreRelais > 0)
    app.UseForwardedHeaders();

// Travail 10e : en-têtes de sécurité sur toutes les réponses. nosniff : jamais de « devinette » de type (un fichier n'est jamais
// exécuté comme script) ; no-referrer : aucune adresse interne ne fuit ; DENY : l'API ne s'affiche jamais dans un cadre.
app.Use(async (contexte, suivant) =>
{
    contexte.Response.Headers["X-Content-Type-Options"] = "nosniff";
    contexte.Response.Headers["Referrer-Policy"] = "no-referrer";
    contexte.Response.Headers["X-Frame-Options"] = "DENY";
    await suivant();
});
app.UseMiddleware<GestionnaireExceptionsGlobalMiddleware>();
// AUDIT Z16 : HSTS hors développement (le navigateur n'essaie plus jamais l'API en HTTP).
if (!app.Environment.IsDevelopment())
    app.UseHsts();
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection(); // en local l'API n'écoute qu'en http
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
// Travail 13d : sondé par l'hébergeur et docker-compose. 200 = sain ou dégradé (disque ≥ 80 %), 503 = base injoignable.
// Audit S1 : publique (la sonde n'a pas de compte) ; la réponse ne dit que Healthy/Degraded/Unhealthy, jamais le détail ;
// limite globale par IP gardée, pour qu'un appelant ne fasse pas interroger la base en boucle.
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

/// <summary>Point d'entrée de l'Api, exposé en classe partielle pour permettre son utilisation par <c>WebApplicationFactory</c> dans les tests d'intégration.</summary>
public partial class Program
{
}
