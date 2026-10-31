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
    private readonly RegistreDoubleAuthentification _registre;
    private readonly TimeProvider _horloge;

    public ConnexionModel(IOptions<OptionsCompteAdmin> options, ILogger<ConnexionModel> logger, RegistreDoubleAuthentification registre, TimeProvider horloge)
    {
        _options = options.Value;
        _logger = logger;
        _registre = registre;
        _horloge = horloge;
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
        var maintenant = _horloge.GetUtcNow();
        if (_registre.EstVerrouilleGlobalement(maintenant))
        {
            _logger.LogWarning("Connexion au tableau de bord suspendue (trop d'échecs) ; essai depuis {AdresseIp}", HttpContext.Connection.RemoteIpAddress);
            MessageErreur = "Trop d'échecs de connexion : le tableau de bord est verrouillé pendant 15 minutes.";
            return Page();
        }

        var hacheur = new PasswordHasher<object>();
        var motDePasseValide = !string.IsNullOrEmpty(_options.MotDePasseHache)
            && hacheur.VerifyHashedPassword(null!, _options.MotDePasseHache, MotDePasse) != PasswordVerificationResult.Failed;

        if (NomUtilisateur != _options.NomUtilisateur || !motDePasseValide)
        {
            // L'adresse retenue derrière les relais (S-5) : sur Render, elle doit être celle du poste qui essaie, pas celle d'un relais.
            _logger.LogWarning("Connexion au tableau de bord refusée depuis {AdresseIp}", HttpContext.Connection.RemoteIpAddress);
            _registre.EnregistrerEchecGlobal(maintenant);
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
