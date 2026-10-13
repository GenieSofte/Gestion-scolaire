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

    public void OnGet()
    {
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

        var identite = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, NomUtilisateur)],
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identite));

        return RedirectToPage("/Index");
    }
}
