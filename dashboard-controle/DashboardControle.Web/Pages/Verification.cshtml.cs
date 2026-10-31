using System.Security.Claims;
using DashboardControle.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace DashboardControle.Web.Pages;

/// <summary>Deuxième étape de la connexion : le code à 6 chiffres de l'application d'authentification. Accessible seulement avec l'étape
/// intermédiaire (mot de passe déjà vérifié, 5 minutes) ; un code ne sert qu'une fois ; 5 codes faux renvoient au mot de passe.</summary>
[AllowAnonymous]
[EnableRateLimiting("connexion")]
public sealed class VerificationModel : PageModel
{
    private readonly OptionsCompteAdmin _options;
    private readonly RegistreDoubleAuthentification _registre;
    private readonly TimeProvider _horloge;

    public VerificationModel(IOptions<OptionsCompteAdmin> options, RegistreDoubleAuthentification registre, TimeProvider horloge)
    {
        _options = options.Value;
        _registre = registre;
        _horloge = horloge;
    }

    [BindProperty]
    public string Code { get; set; } = string.Empty;

    public string? MessageErreur { get; set; }

    [TempData]
    public string? MessageInformation { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (await EtapeDeuxAsync() is null) return Expiree();
        if (!_options.DoubleAuthentificationConfiguree) return RedirectToPage("/ActiverDoubleAuthentification");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var etape = await EtapeDeuxAsync();
        if (etape is null) return Expiree();
        if (!_options.DoubleAuthentificationConfiguree) return RedirectToPage("/ActiverDoubleAuthentification");

        var idEtape = etape.FindFirstValue(DoubleAuthentification.RevendicationEtape) ?? string.Empty;
        var maintenant = _horloge.GetUtcNow();
        if (_registre.EstBrulee(idEtape, maintenant) || _registre.EstVerrouilleGlobalement(maintenant))
        {
            await HttpContext.SignOutAsync(DoubleAuthentification.SchemaEtapeDeux);
            return Expiree();
        }

        var periode = CodeTotp.Verifier(_options.SecretDoubleAuthentification, Code, _horloge.GetUtcNow());

        if (periode is null || !_registre.ReserverPeriode(periode.Value))
        {
            Code = string.Empty;
            var essais = _registre.CompterEchec(idEtape);
            _registre.EnregistrerEchecGlobal(maintenant);
            if (essais >= DoubleAuthentification.EssaisMax)
            {
                _registre.Bruler(idEtape, maintenant);
                await HttpContext.SignOutAsync(DoubleAuthentification.SchemaEtapeDeux);
                MessageInformation = "Trop de codes incorrects. Par sécurité, recommencez la connexion depuis le mot de passe.";
                return RedirectToPage("/Connexion");
            }

            MessageErreur = periode is null
                ? $"Code incorrect. Vérifiez l'heure de votre téléphone, puis saisissez le code affiché maintenant ({DoubleAuthentification.EssaisMax - essais} essai(s) restant(s))."
                : "Ce code a déjà servi. Attendez le suivant dans votre application, puis saisissez-le.";
            return Page();
        }

        _registre.Bruler(idEtape, maintenant);
        _registre.ReinitialiserEchecsGlobaux();
        await HttpContext.SignOutAsync(DoubleAuthentification.SchemaEtapeDeux);
        var identite = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, etape.Identity!.Name!), new Claim(DoubleAuthentification.RevendicationVerifiee, "totp")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identite));
        return RedirectToPage("/Index");
    }

    private async Task<ClaimsPrincipal?> EtapeDeuxAsync()
    {
        var resultat = await HttpContext.AuthenticateAsync(DoubleAuthentification.SchemaEtapeDeux);
        return resultat.Succeeded ? resultat.Principal : null;
    }

    private IActionResult Expiree()
    {
        MessageInformation = "Votre session de connexion a expiré. Saisissez à nouveau votre mot de passe.";
        return RedirectToPage("/Connexion");
    }
}
