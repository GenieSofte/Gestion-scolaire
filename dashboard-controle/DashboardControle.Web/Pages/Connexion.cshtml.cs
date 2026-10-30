using System.Security.Claims;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Pages;

[AllowAnonymous]
[EnableRateLimiting("connexion")]
public sealed class ConnexionModel : PageModel
{
    private readonly OptionsCompteAdmin _options;
    private readonly ILogger<ConnexionModel> _logger;

    public ConnexionModel(IOptions<OptionsCompteAdmin> options, ILogger<ConnexionModel> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    [BindProperty]
    public string NomUtilisateur { get; set; } = string.Empty;

    [BindProperty]
    public string MotDePasse { get; set; } = string.Empty;

    public string? MessageErreur { get; set; }

    /// <summary>Message transmis par l'étape du code (étape expirée, trop d'essais).</summary>
    [TempData]
    public string? MessageInformation { get; set; }

    public void OnGet()
    {
        MessageErreur = MessageInformation;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var hacheur = new PasswordHasher<object>();
        var motDePasseValide = !string.IsNullOrEmpty(_options.MotDePasseHache)
            && hacheur.VerifyHashedPassword(null!, _options.MotDePasseHache, MotDePasse) != PasswordVerificationResult.Failed;

        if (NomUtilisateur != _options.NomUtilisateur || !motDePasseValide)
        {
            // L'adresse retenue derrière les relais (S-5) : sur Render, elle doit être celle du poste qui essaie, pas celle d'un relais.
            _logger.LogWarning("Connexion au tableau de bord refusée depuis {AdresseIp}", HttpContext.Connection.RemoteIpAddress);
            MessageErreur = "Identifiants invalides.";
            return Page();
        }

        // Mot de passe juste : PAS encore de session. Seulement l'étape intermédiaire (5 min), qui mène au code de l'application
        // d'authentification — ou, tant que la double authentification n'est pas configurée, à son activation.
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(DoubleAuthentification.SchemaEtapeDeux, DoubleAuthentification.PrincipalEtapeDeux(NomUtilisateur));

        return RedirectToPage(_options.DoubleAuthentificationConfiguree ? "/Verification" : "/ActiverDoubleAuthentification");
    }
}
