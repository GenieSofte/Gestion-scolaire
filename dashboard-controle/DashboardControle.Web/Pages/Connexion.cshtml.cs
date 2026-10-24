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

    public ConnexionModel(IOptions<OptionsCompteAdmin> options) => _options = options.Value;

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
