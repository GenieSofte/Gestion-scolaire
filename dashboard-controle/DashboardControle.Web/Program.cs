using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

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

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Connexion";
        options.AccessDeniedPath = "/Connexion";
    });

builder.Services.AddAuthorization(options =>
{
    // Tout est protégé par défaut ; seule la page Connexion porte [AllowAnonymous].
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddRazorPages();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();

/// <summary>Point d'entrée exposé en classe partielle pour WebApplicationFactory dans les tests.</summary>
public partial class Program
{
}
